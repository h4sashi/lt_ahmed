import { readFile } from 'node:fs/promises';
import { pathToFileURL } from 'node:url';
import { createPool } from '../services/db.mjs';
import { validateSnapshot } from './import-snapshot.mjs';
import { digest,requireThat } from '../services/core.mjs';
export async function reconcile(pool,snapshot) {
 validateSnapshot(snapshot);let expectedTotal=0n,actualTotal=0n;const discrepancies=[];
 const {rows:[game]}=await pool.query('SELECT * FROM economy.games WHERE game_id=$1',[snapshot.gameId]);
 requireThat(game?.title_id===snapshot.titleId,'reconciliation_title_mismatch');
 for(const p of snapshot.players) {
  expectedTotal+=BigInt(p.balance);
  const {rows:[record]}=await pool.query(`SELECT w.balance::text,r.total_claims::text,r.last_claim_day::text,
   coalesce((SELECT jsonb_agg(item_id ORDER BY item_id) FROM economy.inventory i WHERE i.game_id=p.game_id AND i.player_id=p.player_id),'[]') AS inventory
   FROM economy.players p JOIN economy.wallets w USING(game_id,player_id) JOIN economy.reward_state r USING(game_id,player_id)
   WHERE p.game_id=$1 AND p.playfab_id=$2`,[snapshot.gameId,p.playfabId]);
  if(record)actualTotal+=BigInt(record.balance);
  const expectedItems=[...new Set([...game.default_items,...p.inventory])].sort();
  if(!record||record.balance!==String(p.balance)||record.total_claims!==String(p.totalClaims)||(record.last_claim_day||'')!==p.lastClaimDay||JSON.stringify(record.inventory)!==JSON.stringify(expectedItems))
   discrepancies.push(digest(p.playfabId).slice(0,16));
 }
 const {rows:[count]}=await pool.query('SELECT count(*)::text AS count FROM economy.players WHERE game_id=$1 AND ready',[snapshot.gameId]);
 const extraReady=BigInt(count.count)-BigInt(snapshot.players.length);
 return {matches:discrepancies.length===0&&extraReady===0n,expectedPlayers:snapshot.players.length,readyPlayers:count.count,extraReadyPlayers:extraReady.toString(),expectedTotal:expectedTotal.toString(),actualTotal:actualTotal.toString(),discrepancyHashes:discrepancies};
}
if(import.meta.url===pathToFileURL(process.argv[1]).href) {
 requireThat(process.argv[2]&&process.env.MIGRATION_DATABASE_URL,'snapshot_and_database_required');
 const pool=createPool(process.env.MIGRATION_DATABASE_URL);
 try {const result=await reconcile(pool,JSON.parse(await readFile(process.argv[2],'utf8')));console.log(JSON.stringify(result));if(!result.matches)process.exitCode=1;}
 finally {await pool.end();}
}
