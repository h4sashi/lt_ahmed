import { randomBytes,randomUUID } from 'node:crypto';
import { transaction } from './db.mjs';
import { requireThat,hash,digest,publicId,integer,safeInteger,equalSecret } from './core.mjs';
import { productView,alreadyIncluded,catalogueCurrent } from './catalogue.mjs';
export class Commerce {
 constructor(pool,config,identity,economy) { Object.assign(this,{pool,config,identity,economy}); }
 async products() {
  const {rows}=await this.pool.query(`SELECT p.*,COALESCE(to_jsonb(g)->>'catalogue_version','game-shop-v2') AS catalogue_version FROM economy.products p JOIN economy.games g USING(game_id) WHERE p.game_id=$1 AND p.store_visible ORDER BY sku`,[this.config.gameId]);
  return rows.map(p=>productView(p,this.config));
 }
 async recipient(value) {
  await this.economy.game();
  return this.identity.recipient(publicId(value),async id=>{
   const {rows:[p]}=await this.pool.query('SELECT playfab_id FROM economy.players WHERE game_id=$1 AND lower(public_id)=$2 AND ready',[this.config.gameId,id]);
   return p?.playfab_id;
  });
 }
 async checkout(input) {
  requireThat(this.config.paymentsEnabled,'checkout_disabled',503);
  requireThat(input.gameId===this.config.gameId,'unknown_game',404);
  requireThat(typeof input.checkoutKey==='string'&&/^[a-f0-9-]{36}$/.test(input.checkoutKey),'invalid_checkout_key');
  requireThat(typeof input.receiptToken==='string'&&/^[a-zA-Z0-9_-]{43}$/.test(input.receiptToken),'invalid_receipt_token');
  requireThat(typeof input.email==='string'&&input.email.length<=254&&/^[^\s@]+@[^\s@]+\.[^\s@]+$/.test(input.email),'invalid_receipt_email');
  const quantity=integer(input.quantity,1,10),identity=await this.recipient(input.playerId);
  const player=await this.economy.player(identity);
  const requested={game:input.gameId,playfabId:identity.playfabId,sku:input.sku,quantity,email:input.email.trim(),receiptHash:hash(input.receiptToken)};
  return transaction(this.pool,async db=>{
   await db.query('SELECT FROM economy.players WHERE game_id=$1 AND player_id=$2 FOR UPDATE',[player.game_id,player.player_id]);
   const {rows:[existing]}=await db.query('SELECT * FROM economy.orders WHERE checkout_key=$1',[input.checkoutKey]);
   if(existing) { requireThat(existing.checkout_digest===digest(requested),'checkout_conflict',409);return {reference:existing.reference}; }
   const {rows:[p]}=await db.query('SELECT * FROM economy.products WHERE game_id=$1 AND sku=$2',[player.game_id,input.sku]);
   requireThat(!alreadyIncluded(input.sku),'included_in_build',409);
   requireThat(p?.enabled&&p.mapping_approved&&p.price_kobo!==null,'product_unavailable',409);
   requireThat(!p.test_only||this.config.mode==='test','test_product_requires_test_mode',409);
   const {rows:[included]}=await db.query(`SELECT game_id,default_items,COALESCE(to_jsonb(g)->>'catalogue_version','game-shop-v2') AS catalogue_version FROM economy.games g WHERE game_id=$1`,[player.game_id]);
   requireThat(catalogueCurrent(included),'catalogue_update_required',503);
   requireThat(!p.item_grants.some(item=>(included?.default_items||[]).includes(item)),'already_owned',409);
   requireThat(p.item_grants.length===0||quantity===1,'permanent_item_quantity',409);
   requireThat(p.item_grants.length>0||safeInteger(p.coin_grant)>0,'product_unavailable',409);
   const {rows:[owned]}=await db.query('SELECT item_id FROM economy.inventory WHERE game_id=$1 AND player_id=$2 AND item_id=ANY($3)',[player.game_id,player.player_id,p.item_grants]);
   requireThat(!owned,'already_owned',409);
   const reference='cs_'+randomBytes(20).toString('hex'),orderId=randomUUID();
   const amount=safeInteger(BigInt(p.price_kobo)*BigInt(quantity)),coins=safeInteger(BigInt(p.coin_grant)*BigInt(quantity));
   await db.query(`INSERT INTO economy.orders(order_id,game_id,player_id,reference,checkout_key,checkout_digest,receipt_token_hash,receipt_email,sku,quantity,amount_kobo,currency,coin_grant,item_grants,payment_mode)
    VALUES($1,$2,$3,$4,$5,$6,$7,$8,$9,$10,$11,$12,$13,$14,$15)`,[orderId,player.game_id,player.player_id,reference,input.checkoutKey,digest(requested),requested.receiptHash,requested.email,p.sku,quantity,String(amount),p.currency,String(coins),[...p.item_grants].sort(),this.config.mode]);
   // Reservations do not expire automatically: a late payment must not overlap another permanent grant.
   for(const item of [...p.item_grants].sort()) {
    const {rowCount}=await db.query(`INSERT INTO economy.item_reservations VALUES($1,$2,$3,$4) ON CONFLICT DO NOTHING`,[player.game_id,player.player_id,item,orderId]);
    requireThat(rowCount===1,'item_reserved',409);
   }
   await db.query("INSERT INTO economy.jobs(kind,job_key,order_id,game_id) VALUES('initialize',$1,$2,$3)",['initialize:'+orderId,orderId,this.config.gameId]);
   return {reference};
  });
 }
 async receipt(reference,token) {
  requireThat(/^cs_[a-f0-9]{40}$/.test(reference),'order_not_found',404);
  const {rows:[o]}=await this.pool.query('SELECT reference,receipt_token_hash,sku,quantity,amount_kobo,currency,payment_state,delivery_state,initialization_state,authorization_url FROM economy.orders WHERE reference=$1 AND game_id=$2',[reference,this.config.gameId]);
  requireThat(o&&typeof token==='string'&&equalSecret(hash(token),o.receipt_token_hash),'order_not_found',404);
  delete o.receipt_token_hash;return o;
 }
 async recordEvent(event,rawHash) {
  requireThat(typeof event.event==='string'&&event.event.length<100,'invalid_webhook');
  const supplied=event.data?.reference||event.data?.transaction?.reference;
  const reference=typeof supplied==='string'&&supplied.length<=100?supplied:'unresolved:'+digest({event:event.event,id:String(event.data?.id??'')});
  const payload={reference,id:String(event.data?.id??''),status:event.data?.status??null,domain:event.data?.domain??null,amount:event.data?.amount??null,currency:event.data?.currency??null};
  const key=digest({game:this.config.gameId,event:event.event,payload});
  await transaction(this.pool,async db=>{
   await db.query('INSERT INTO economy.webhook_events(event_key,event_type,reference,body_hash,payload) VALUES($1,$2,$3,$4,$5) ON CONFLICT DO NOTHING',[key,event.event,reference,rawHash,payload]);
   await db.query("INSERT INTO economy.jobs(kind,job_key,event_key,game_id) VALUES('event',$1,$2,$3) ON CONFLICT DO NOTHING",['event:'+key,key,this.config.gameId]);
  });
 }
}
