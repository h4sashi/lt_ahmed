import { randomUUID } from 'node:crypto';
import { transaction } from './db.mjs';
import { AppError,requireThat,safeInteger } from './core.mjs';
import { verifyTransaction } from './paystack.mjs';
export class Worker {
 constructor(pool,config,paystack,economy) { Object.assign(this,{pool,config,paystack,economy});this.running=false; }
 async tick() {
  if(this.running||!this.config.paymentsEnabled||!this.config.economyEnabled) return false;
  this.running=true;let job;
  try {
   job=await transaction(this.pool,async db=>{
    const {rows:[j]}=await db.query(`SELECT * FROM economy.jobs WHERE game_id=$1 AND (state='pending' OR (state='working' AND lease_until<now())) AND next_attempt_at<=now() ORDER BY next_attempt_at,created_at FOR UPDATE SKIP LOCKED LIMIT 1`,[this.config.gameId]);
    if(!j) return;
    const token=randomUUID();
    await db.query("UPDATE economy.jobs SET state='working',attempts=attempts+1,lease_until=now()+interval '45 seconds',lease_token=$2 WHERE job_id=$1",[j.job_id,token]);
    return {...j,attempts:j.attempts+1,lease_token:token};
   });
   if(!job) return false;
   await this.perform(job);
   await this.pool.query("UPDATE economy.jobs SET state='done',lease_until=NULL,error_code=NULL WHERE job_id=$1 AND lease_token=$2",[job.job_id,job.lease_token]);
   return true;
  } catch(error) {
   if(!job) throw error;
   const permanent=['payment_mismatch','already_owned','item_reserved','invalid_item','order_not_deliverable','initialization_uncertain'].includes(error.code||error.message)||job.attempts>=8;
   await this.pool.query(`UPDATE economy.jobs SET state=$3,error_code=$4,lease_until=NULL,next_attempt_at=now()+make_interval(secs=>$5) WHERE job_id=$1 AND lease_token=$2`,[
    job.job_id,job.lease_token,permanent?'review':'pending',error instanceof AppError?error.code:(/^[a-z_]+$/.test(error.message)?error.message:'worker_failed'),Math.min(3600,2**job.attempts*5)]);
   if(permanent&&job.order_id) await this.pool.query("UPDATE economy.orders SET delivery_state='review' WHERE order_id=$1 AND delivery_state='pending'",[job.order_id]);
   return true;
  } finally { this.running=false; }
 }
 async perform(job) {
  if(job.kind==='event') return this.event(job);
  const {rows:[order]}=await this.pool.query('SELECT * FROM economy.orders WHERE order_id=$1',[job.order_id]);
  requireThat(order&&order.game_id===this.config.gameId,'order_not_found',404);
  if(job.kind==='initialize') return this.initialize(order);
  if(job.kind==='verify') return this.verify(order);
  if(job.kind==='fulfill') {
   if(order.delivery_state==='delivered') return;
   await this.economy.game();
   return this.economy.apply({game_id:order.game_id,player_id:order.player_id},'order:'+order.order_id,'store',safeInteger(order.coin_grant),order.item_grants,order.order_id);
  }
 }
 async initialize(order) {
  await this.economy.game();
  if(order.initialization_state==='ready'||order.payment_state!=='pending') return;
  if(order.initialization_state==='started'||order.initialization_state==='uncertain') {
   // An uncertain provider request is reconciled by its original reference, never a fresh payment reference.
   try { await this.verify(order); } catch(error) {
    if(error.code==='payment_mismatch') throw error;
    throw new AppError('initialization_uncertain',409);
   }
   return;
  }
  const {rowCount}=await this.pool.query("UPDATE economy.orders SET initialization_state='started' WHERE order_id=$1 AND initialization_state='pending'",[order.order_id]);
  if(!rowCount) throw new AppError('initialization_uncertain',409);
  try {
   const payment=await this.paystack.initialize(order,this.config.storeUrl+'/?reference='+order.reference);
   requireThat(typeof payment.authorization_url==='string'&&/^https:\/\/(checkout\.paystack\.com|standard\.paystack\.co)\//.test(payment.authorization_url),'payment_provider_rejected',502);
   await transaction(this.pool,async db=>{
    await db.query("UPDATE economy.orders SET initialization_state='ready',authorization_url=$2 WHERE order_id=$1",[order.order_id,payment.authorization_url]);
    await db.query("INSERT INTO economy.jobs(kind,job_key,order_id,next_attempt_at,game_id) VALUES('verify',$1,$2,now()+interval '30 seconds',$3) ON CONFLICT DO NOTHING",['verify:'+order.order_id,order.order_id,this.config.gameId]);
   });
  } catch(error) {
   await this.pool.query("UPDATE economy.orders SET initialization_state='uncertain' WHERE order_id=$1",[order.order_id]);throw error;
  }
 }
 async verify(order) {
  if(order.payment_state==='review'||order.delivery_state==='review') return;
  const payment=await this.paystack.verify(order.reference);
  if(payment?.status!=='success') throw new AppError('payment_pending',503);
  const id=verifyTransaction(order,payment);
  await transaction(this.pool,async db=>{
   const {rowCount}=await db.query("UPDATE economy.orders SET payment_state='verified',transaction_id=$2 WHERE order_id=$1 AND payment_state IN ('pending','verified') AND delivery_state='pending'",[order.order_id,id]);
   if(rowCount) await db.query("INSERT INTO economy.jobs(kind,job_key,order_id,game_id) VALUES('fulfill',$1,$2,$3) ON CONFLICT DO NOTHING",['fulfill:'+order.order_id,order.order_id,this.config.gameId]);
  });
 }
 async event(job) {
  const {rows:[event]}=await this.pool.query('SELECT * FROM economy.webhook_events WHERE event_key=$1',[job.event_key]);
  const {rows:[order]}=await this.pool.query('SELECT * FROM economy.orders WHERE reference=$1 AND game_id=$2',[event.reference,this.config.gameId]);
  if(order) { job.order_id=order.order_id;await this.pool.query('UPDATE economy.jobs SET order_id=$2 WHERE job_id=$1',[job.job_id,order.order_id]); }
  if(order&&event.event_type==='charge.success') {
   // Verify every accepted notification against the provider, including reordered and duplicate events.
   await this.verify(order);
  } else if(order&&/^(refund\.|charge\.dispute\.)/.test(event.event_type)) {
   await transaction(this.pool,async db=>{
    await db.query("UPDATE economy.orders SET payment_state='review',delivery_state='review' WHERE order_id=$1",[order.order_id]);
    await db.query('UPDATE economy.webhook_events SET review_required=true WHERE event_key=$1',[event.event_key]);
   });
  } else if(!order) {
   await this.pool.query('UPDATE economy.webhook_events SET review_required=true WHERE event_key=$1',[event.event_key]);
  }
  await this.pool.query('UPDATE economy.webhook_events SET processed_at=now() WHERE event_key=$1',[event.event_key]);
 }
}
