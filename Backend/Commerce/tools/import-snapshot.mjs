import { readFile } from 'node:fs/promises';
import { pathToFileURL } from 'node:url';
import { createPool,transaction } from '../services/db.mjs';
import { digest,requireThat,integer } from '../services/core.mjs';
export function validateSnapshot(snapshot) {
 requireThat(snapshot.schema===1&&snapshot.gameId&&snapshot.titleId&&snapshot.mappingVersion&&snapshot.mappingVersion!=='unreviewed'&&Array.isArray(snapshot.players),'snapshot_review_required');
 requireThat(Array.isArray(snapshot.quarantine)&&snapshot.quarantine.length===0,'quarantine_requires_resolution');
 const ids=new Set();
 for(const p of snapshot.players) {
  requireThat(typeof p.playfabId==='string'&&typeof p.entityId==='string'&&!ids.has(p.playfabId),'invalid_or_duplicate_player');ids.add(p.playfabId);
  integer(p.balance);integer(p.totalClaims);
  requireThat(p.sourceObject==='LtAhmedEconomyV1'&&p.ownershipVerified===true&&Array.isArray(p.inventory)&&p.inventory.every(i=>typeof i==='string'),'ownership_review_required');
  requireThat(p.lastClaimDay===''||/^\d{4}-\d{2}-\d{2}$/.test(p.lastClaimDay),'invalid_claim_date');
  if(p.lastClaimDay) {const date=new Date(p.lastClaimDay+'T00:00:00Z');requireThat(Number.isFinite(date.getTime())&&date.toISOString().slice(0,10)===p.lastClaimDay&&date.getTime()<=Date.now(),'invalid_claim_date');}
  requireThat((p.totalClaims===0)===(p.lastClaimDay===''),'invalid_claim_history');
  requireThat(p.publicId===null||/^[a-zA-Z0-9_]{3,20}$/.test(p.publicId),'invalid_public_id');
 }
 return snapshot;
}
export async function importSnapshot(pool,snapshot,{apply=false,actor='operator'}={}) {
 validateSnapshot(snapshot);let imported=0,replayed=0;
 const {rows:[game]}=await pool.query('SELECT * FROM economy.games WHERE game_id=$1',[snapshot.gameId]);
 requireThat(game&&game.title_id===snapshot.titleId&&game.authority==='staging','staging_title_mismatch');
 for(const player of snapshot.players) {
  const checksum=digest({player,mappingVersion:snapshot.mappingVersion});
  await transaction(pool,async db=>{
   const {rows:[existing]}=await db.query('SELECT snapshot_hash FROM economy.migration_runs WHERE game_id=$1 AND playfab_id=$2',[snapshot.gameId,player.playfabId]);
   if(existing) { requireThat(existing.snapshot_hash===checksum,'migration_snapshot_conflict');replayed++;return; }
   const items=[...new Set([...game.default_items,...player.inventory])].sort();
   const known=await db.query('SELECT item_id FROM economy.items WHERE game_id=$1 AND item_id=ANY($2)',[snapshot.gameId,items]);
   requireThat(known.rowCount===items.length,'unmapped_inventory_item');
   const {rows:[current]}=await db.query('SELECT ready FROM economy.players WHERE game_id=$1 AND playfab_id=$2',[snapshot.gameId,player.playfabId]);
   requireThat(!current?.ready,'existing_wallet_requires_reconciliation');
   if(!apply) { imported++;return; }
   const {rows:[p]}=await db.query(`INSERT INTO economy.players(game_id,playfab_id,entity_id,public_id) VALUES($1,$2,$3,$4)
    ON CONFLICT(game_id,playfab_id) DO UPDATE SET entity_id=EXCLUDED.entity_id,public_id=EXCLUDED.public_id RETURNING player_id`,[snapshot.gameId,player.playfabId,player.entityId,player.publicId?.toLowerCase()]);
   await db.query('SELECT economy.apply_operation($1,$2,$3,$4,$5,$6,$7,NULL,$8)',[snapshot.gameId,p.player_id,'migration:'+player.playfabId,checksum,'migration',String(player.balance),items,
    {totalClaims:player.totalClaims,lastClaimDay:player.lastClaimDay,actor,reason:'Reviewed opening snapshot '+snapshot.mappingVersion}]);
   await db.query("INSERT INTO economy.migration_runs(game_id,playfab_id,snapshot_hash,mapping_version,status) VALUES($1,$2,$3,$4,'imported')",[snapshot.gameId,player.playfabId,checksum,snapshot.mappingVersion]);imported++;
  });
 }
 return {mode:apply?'applied':'dry-run',imported,replayed};
}
if(import.meta.url===pathToFileURL(process.argv[1]).href) {
 requireThat(process.env.DEPLOYMENT_ENVIRONMENT==='staging','staging_import_only');
 requireThat(process.argv[2]&&process.env.MIGRATION_DATABASE_URL,'snapshot_and_owner_connection_required');
 const pool=createPool(process.env.MIGRATION_DATABASE_URL);
 try { console.log(JSON.stringify(await importSnapshot(pool,JSON.parse(await readFile(process.argv[2],'utf8')),{apply:process.argv.includes('--apply-staging'),actor:process.env.OPERATOR_NAME||'operator'}))); }
 catch(error) { console.error(/^[a-z_]+$/.test(error.message)?error.message:'snapshot_import_failed');process.exitCode=1; }
 finally { await pool.end(); }
}
