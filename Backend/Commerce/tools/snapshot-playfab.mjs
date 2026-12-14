import { writeFile } from 'node:fs/promises';
import { loadConfig } from '../config/games.mjs';
import { Identity } from '../services/identity.mjs';
import { requireThat } from '../services/core.mjs';
const config=loadConfig(),identity=new Identity(config.playfab);
const output=process.argv[2],segment=process.env.PLAYFAB_EXPORT_SEGMENT_ID;
requireThat(output&&segment,'output_and_segment_required');
requireThat(process.env.DEPLOYMENT_ENVIRONMENT==='staging','staging_export_only');
const auth=await identity.playfab('Authentication/GetEntityToken',{});
const token=auth.EntityToken;requireThat(token,'title_entity_token_required');
let continuation,players=[],quarantine=[];const seen=new Set();
do {
 const page=await identity.playfab('Server/GetPlayersInSegment',{SegmentId:segment,MaxBatchSize:100,ContinuationToken:continuation});
 for(const profile of page.PlayerProfiles||[]) {
  const playfabId=profile.PlayerId;if(!playfabId||seen.has(playfabId))continue;seen.add(playfabId);
  try {
   const info=await identity.playfab('Server/GetUserAccountInfo',{PlayFabId:playfabId});
   const entityId=info.UserInfo?.TitleInfo?.TitlePlayerAccount?.Id;requireThat(entityId,'missing_entity');
   const response=await fetch(`https://${config.playfab.titleId}.playfabapi.com/Object/GetObjects`,{method:'POST',headers:{'Content-Type':'application/json','X-EntityToken':token},
    body:JSON.stringify({Entity:{Id:entityId,Type:'title_player_account'},EscapeObject:false}),signal:AbortSignal.timeout(10000)});
   const body=await response.json();requireThat(response.ok&&body.code===200,'object_export_failed');
   const record=body.data?.Objects?.LtAhmedEconomyV1?.DataObject;
   requireThat(record&&record.schema===1&&Number.isSafeInteger(record.balance)&&record.balance>=0&&Number.isSafeInteger(record.totalClaims)&&record.totalClaims>=0,'missing_or_invalid_wallet');
   players.push({playfabId,entityId,publicId:info.UserInfo.TitleInfo.DisplayName||null,balance:record.balance,totalClaims:record.totalClaims,lastClaimDay:record.lastClaimUtc,
    inventory:[],ownershipVerified:false,sourceObject:'LtAhmedEconomyV1',sourceProfileVersion:body.data.ProfileVersion});
  } catch { quarantine.push({playfabId,reason:'missing_or_invalid_source_requires_review'}); }
 }
 continuation=page.ContinuationToken;
} while(continuation);
await writeFile(output,JSON.stringify({schema:1,gameId:config.gameId,titleId:config.playfab.titleId,mappingVersion:'unreviewed',exportedAt:new Date().toISOString(),players,quarantine},null,2),{mode:0o600,flag:'wx'});
console.log(JSON.stringify({exported:players.length,quarantined:quarantine.length,ownershipReviewRequired:true}));
