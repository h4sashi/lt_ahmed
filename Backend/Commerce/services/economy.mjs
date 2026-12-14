import { transaction } from './db.mjs';
import { alreadyIncluded,catalogueCurrent } from './catalogue.mjs';
import { AppError, digest, requireThat, safeInteger, operationId } from './core.mjs';
export class Economy {
 constructor(pool,config) { this.pool=pool;this.config=config; }
 async game(db=this.pool) {
  const {rows:[g]}=await db.query('SELECT * FROM economy.games WHERE game_id=$1',[this.config.gameId]);
  requireThat(g&&g.title_id===this.config.playfab.titleId,'title_configuration_mismatch',503);
  requireThat(this.config.economyEnabled&&g.authority!=='disabled','economy_disabled',503);
  requireThat(g.authority!=='active'||this.config.liveApproved,'cutover_not_approved',503);
  return g;
 }
 async player(identity) {
  const game=await this.game();
  // Public IDs are only indexed after the same PlayFab identity has been verified server-side.
  const name=/^[a-zA-Z0-9_]{3,20}$/.test(identity.publicId||'')?identity.publicId.toLowerCase():null;
  const p=await transaction(this.pool,async db=>{
   // Serialize first provisioning as well as later updates: both the account and public-name indexes are unique.
   await db.query('SELECT pg_advisory_xact_lock(hashtext($1),hashtext($2))',[game.game_id,identity.playfabId]);
   try {
    const {rows:[record]}=await db.query(`INSERT INTO economy.players(game_id,playfab_id,entity_id,public_id) VALUES($1,$2,$3,$4)
     ON CONFLICT(game_id,playfab_id) DO UPDATE SET entity_id=EXCLUDED.entity_id,public_id=EXCLUDED.public_id RETURNING *`,[game.game_id,identity.playfabId,identity.entityId,name]);
    return record;
   } catch(error) {
    if(error.code==='23505'&&error.constraint==='player_public_id') throw new AppError('player_id_conflict',409);
    throw error;
   }
  });
  if(!p.ready&&game.new_accounts_after&&Number.isFinite(Date.parse(identity.createdAt))&&Date.parse(identity.createdAt)>=Date.parse(game.new_accounts_after)) {
   await this.apply(p,'signup:'+identity.playfabId,'signup',safeInteger(game.signup_coins),game.default_items);
   p.ready=true;
  }
  requireThat(p.ready,'migration_required',409);
  return p;
 }
 async apply(player,id,source,delta,items=[],order=null,metadata={},db=this.pool) {
  operationId(id);
  const command={game:player.game_id,player:player.player_id,id,source,delta:String(delta),items:[...items].sort(),order,metadata};
  const {rows:[row]}=await db.query('SELECT economy.apply_operation($1,$2,$3,$4,$5,$6,$7,$8,$9) AS receipt',[
   player.game_id,player.player_id,id,digest(command),source,String(delta),command.items,order,metadata]);
  return row.receipt;
 }
 async state(player,db=this.pool) {
  const {rows:[row]}=await db.query(`SELECT w.balance::text,w.version::text,r.total_claims::text,r.last_claim_day::text,
    now() AS server_utc,(date_trunc('day',now() AT TIME ZONE 'UTC')+interval '1 day') AT TIME ZONE 'UTC' AS next_reset,
    coalesce((SELECT jsonb_agg(item_id ORDER BY item_id) FROM (SELECT item_id FROM economy.inventory i WHERE i.game_id=w.game_id AND i.player_id=w.player_id UNION SELECT unnest(g.default_items)) AS entitlements),'[]') AS inventory,
    COALESCE(to_jsonb(g)->>'catalogue_version','game-shop-v2') AS catalogue_version
   FROM economy.wallets w JOIN economy.reward_state r USING(game_id,player_id) JOIN economy.games g ON g.game_id=w.game_id WHERE w.game_id=$1 AND w.player_id=$2`,[player.game_id,player.player_id]);
  requireThat(row,'migration_required',409);
  const total=safeInteger(row.total_claims),today=row.server_utc.toISOString().slice(0,10),claimed=row.last_claim_day>=today;
  const complete=total%7,count=claimed&&complete===0&&total>0?7:complete;
  return {Success:true,Message:'',Balance:safeInteger(row.balance),Version:row.version,Inventory:row.inventory,CatalogueVersion:row.catalogue_version,
   DailyCoins:[20,25,30,35,40,50,100],CurrentDay:claimed?Math.max(1,count):complete+1,ClaimedCount:count,CanClaim:!claimed,
   ClaimedAmount:0,ServerUtc:row.server_utc.toISOString(),NextResetUtc:row.next_reset.toISOString()};
 }
 async claim(player,id) {
  // Receipt lookup in apply_operation happens before daily eligibility, preserving the original retry result across midnight.
  const receipt=await this.apply(player,operationId(id),'daily',0);
  const state=await this.state(player);state.ClaimedAmount=safeInteger(receipt.delta);return state;
 }
 async purchase(player,id,sku) {
  requireThat(typeof sku==='string'&&sku.length<=100,'invalid_sku');
  return transaction(this.pool,async db=>{
   await db.query('SELECT FROM economy.players WHERE game_id=$1 AND player_id=$2 FOR UPDATE',[player.game_id,player.player_id]);
   const {rows:[old]}=await db.query('SELECT receipt,player_id,source FROM economy.wallet_transactions WHERE game_id=$1 AND operation_id=$2',[player.game_id,operationId(id)]);
   if(old) {
    requireThat(old.player_id===player.player_id&&old.source==='spend'&&old.receipt.metadata?.sku===sku,'operation_conflict',409);
    return this.state(player,db);
   }
   requireThat(!alreadyIncluded(sku),'included_in_build',409);
   const {rows:[product]}=await db.query('SELECT * FROM economy.products WHERE game_id=$1 AND sku=$2',[player.game_id,sku]);
   requireThat(product?.mapping_approved&&product.coin_cost!==null&&product.item_grants.length>0,'item_unavailable',409);
   const {rows:[game]}=await db.query(`SELECT game_id,default_items,COALESCE(to_jsonb(g)->>'catalogue_version','game-shop-v2') AS catalogue_version FROM economy.games g WHERE game_id=$1`,[player.game_id]);
   requireThat(catalogueCurrent(game),'catalogue_update_required',503);
   requireThat(!product.item_grants.some(item=>(game?.default_items||[]).includes(item)),'already_owned',409);
   const cost=safeInteger(product.coin_cost),bonus=safeInteger(product.coin_grant);
   requireThat(bonus<cost||bonus===0,'invalid_shop_definition',409);
   const {rows:[wallet]}=await db.query('SELECT balance FROM economy.wallets WHERE game_id=$1 AND player_id=$2',[player.game_id,player.player_id]);
   requireThat(safeInteger(wallet.balance)>=cost,'insufficient_or_excess_balance',409);
   // The gross cost is checked before applying the atomic net cost and all ownership grants.
   await this.apply(player,id,'spend',bonus-cost,product.item_grants,null,{sku},db);
   return this.state(player,db);
  });
 }
}
