import { readFile } from 'node:fs/promises';
import { createPool } from '../services/db.mjs';
import { requireThat,integer,digest,operationId } from '../services/core.mjs';
requireThat(process.env.DEPLOYMENT_ENVIRONMENT==='staging','staging_support_only');
requireThat(process.argv[2]&&process.env.MIGRATION_DATABASE_URL,'command_file_required');
const command=JSON.parse(await readFile(process.argv[2],'utf8'));
requireThat(command.actor&&command.reason&&command.gameId&&command.playfabId&&Array.isArray(command.items),'audit_reason_required');
integer(command.delta,-2147483647,2147483647);operationId(command.operationId);
if(!process.argv.includes('--apply-staging')) {console.log('Validated support adjustment; no changes made. Review and pass --apply-staging to apply.');}
else {
 const pool=createPool(process.env.MIGRATION_DATABASE_URL);
 try {
  const {rows:[player]}=await pool.query('SELECT p.* FROM economy.players p JOIN economy.games g USING(game_id) WHERE p.game_id=$1 AND p.playfab_id=$2 AND g.authority=$3',[command.gameId,command.playfabId,'staging']);requireThat(player,'staging_player_required');
  await pool.query('SELECT economy.apply_operation($1,$2,$3,$4,$5,$6,$7,NULL,$8)',[command.gameId,player.player_id,command.operationId,digest(command),'support',String(command.delta),[...command.items].sort(),{actor:command.actor,reason:command.reason}]);
  console.log('Support operation recorded in the ledger and audit log.');
 }finally{await pool.end();}
}
