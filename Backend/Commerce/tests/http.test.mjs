import test from 'node:test';
import { existsSync } from 'node:fs';
import assert from 'node:assert/strict';
import { createHmac } from 'node:crypto';
import { createApp } from '../app.mjs';
import { verifyWebhook,verifyTransaction } from '../services/paystack.mjs';
import { Identity } from '../services/identity.mjs';
import { loadConfig } from '../config/games.mjs';
const secret='whsec_private-test-secret';
const signed=(body,time=Math.floor(Date.now()/1000))=>'t='+time+',v1=whk_test:'+createHmac('sha512',secret).update(time+'.').update(body).digest('hex');
test('timestamped signatures use raw bytes, reject stale/forged headers and do not downgrade',()=>{
 const raw=Buffer.from('{ "event": "charge.success", "amount": 1.50 }'),config={webhookSecret:secret,key:'legacy',legacyWebhook:true};
 assert.equal(verifyWebhook(raw,{'paystack-signature':signed(raw)},config),true);
 assert.equal(verifyWebhook(Buffer.from(JSON.stringify(JSON.parse(raw))),{'paystack-signature':signed(raw)},config),false);
 assert.equal(verifyWebhook(raw,{'paystack-signature':signed(raw,1)},config),false);
 assert.equal(verifyWebhook(raw,{'paystack-signature':'t=1,t=2,v1=no'},config),false);
 const old=createHmac('sha512','legacy').update(raw).digest('hex');
 assert.equal(verifyWebhook(raw,{'paystack-signature':'invalid','x-paystack-signature':old},config),false);
 assert.equal(verifyWebhook(raw,{'x-paystack-signature':old},config),true);
 assert.equal(verifyWebhook(raw,{'x-paystack-signature':old},{...config,legacyWebhook:false}),false);
});
test('session tickets derive identity from the verified title response, not client-supplied recipient',async()=>{
 let request;
 const identity=new Identity({titleId:'TEST',secret:'private'},async(url,options)=>{request={url,options};return {code:200,data:{IsSessionTicketExpired:false,UserInfo:{PlayFabId:'OWNER',TitleInfo:{TitlePlayerAccount:{Id:'ENTITY'},DisplayName:'shadow'}}}};});
 assert.equal((await identity.authenticate('ticket-fixture')).playfabId,'OWNER');assert.equal(request.url,'https://TEST.playfabapi.com/Server/AuthenticateSessionTicket');
 await assert.rejects(identity.authenticate(null),/session_required/);
 const expired=new Identity({titleId:'TEST',secret:'private'},async()=>({code:200,data:{IsSessionTicketExpired:true,UserInfo:{PlayFabId:'OWNER'}}}));
 await assert.rejects(expired.authenticate('expired-ticket'),/session_expired_or_invalid/);
});
test('recipient mapping is corroborated with Server/GetUserAccountInfo and never matched by email',async()=>{
 const identity=new Identity({titleId:'TEST',secret:'private'},async()=>({code:200,data:{UserInfo:{PlayFabId:'OWNER',TitleInfo:{DisplayName:'shadow',TitlePlayerAccount:{Id:'ENTITY'}}}}}));
 assert.equal((await identity.recipient(' Shadow ',async name=>{assert.equal(name,'shadow');return 'OWNER';})).playfabId,'OWNER');
 await assert.rejects(identity.recipient('other',async()=> 'OWNER'),/player_not_found/);
 await assert.rejects(identity.recipient('email@example.invalid',async()=> 'OWNER'),/invalid_player_id/);
});
test('live payment configuration requires explicit approval and mode-correct credentials',()=>{
 assert.throws(()=>loadConfig({PAYMENTS_ENABLED:'true',PAYSTACK_MODE:'live'}),/live_payments_require_cutover_approval/);
 assert.equal(loadConfig({}).paymentsEnabled,false);
 assert.throws(()=>loadConfig({PAYMENTS_ENABLED:'true',DATABASE_URL:'fixture',PLAYFAB_TITLE_ID:'T',PLAYFAB_SECRET_KEY:'S',PAYSTACK_SECRET_KEY:'sk_live_x',PAYSTACK_WEBHOOK_SECRET:secret,STORE_PUBLIC_URL:'https://example.com'}),/payment_key_mode_mismatch/);
});
async function httpFixture(run) {
 const seen={events:0,claims:0,purchases:0};
 const config={configured:true,economyEnabled:true,paymentsEnabled:true,gameId:'cold-state',paystack:{webhookSecret:secret}};
 const identity={authenticate:async ticket=>{assert.equal(ticket,'valid-ticket');return {playfabId:'VERIFIED'};}};
 const economy={player:async identity=>{assert.equal(identity.playfabId,'VERIFIED');return identity;},state:async()=>({Balance:400}),
  claim:async()=>{seen.claims++;return {Balance:420};},purchase:async()=>{seen.purchases++;return {Balance:200};}};
 const commerce={products:async()=>[],recordEvent:async()=>{seen.events++;},receipt:async()=>{throw Error('database-private-text');}};
 const server=createApp({config,identity,economy,commerce,logger:{error:()=>{}}});await new Promise(resolve=>server.listen(0,'127.0.0.1',resolve));
 const url='http://127.0.0.1:'+server.address().port;
 try { await run({url,seen}); } finally {server.closeAllConnections();await new Promise(resolve=>server.close(resolve));}
}
test('HTTP webhook rejects unsigned requests and persists accepted events before acknowledgment',()=>httpFixture(async({url,seen})=>{
 const raw=Buffer.from('{"event":"charge.success","data":{"reference":"fixture"}}');
 assert.equal((await fetch(url+'/api/webhook/paystack',{method:'POST',body:raw})).status,401);assert.equal(seen.events,0);
 assert.equal((await fetch(url+'/api/webhook/paystack',{method:'POST',body:raw,headers:{'paystack-signature':signed(raw)}})).status,200);assert.equal(seen.events,1);
}));
test('HTTP economy rejects arbitrary grants and client prices; verified session permits daily claims',()=>httpFixture(async({url,seen})=>{
 const post=async(path,input)=>fetch(url+path,{method:'POST',headers:{Authorization:'Bearer valid-ticket','Content-Type':'application/json'},body:JSON.stringify(input)});
 assert.equal((await post('/api/economy/reward',{kind:'cash',amount:999,playerId:'VICTIM'})).status,403);
 assert.equal((await post('/api/economy/spend',{sku:'item',amount:1})).status,400);
 assert.equal((await post('/api/economy/reward',{kind:'daily',operationId:'day-one',playerId:'VICTIM'})).status,200);
 assert.equal(seen.claims,1);assert.equal(seen.purchases,0);
 assert.equal((await fetch(url+'/internal/economy/operation',{method:'POST',body:'{}'})).status,404);
}));
test('HTTP errors never disclose provider/database messages or secrets',()=>httpFixture(async({url})=>{
 const response=await fetch(url+'/api/orders/fixture');assert.equal(response.status,500);assert.deepEqual(await response.json(),{error:'service_unavailable'});
}));
test('PlayFab cutover guard preserves legacy behavior until selected and never replaces XP handlers',async t=>{
 if(!existsSync(new URL('../../PlayFab/disable-legacy-economy.js',import.meta.url))) {t.skip('Unity repository guard fixture is not part of the standalone Commerce repository');return;}
 const vm=await import('node:vm');const {readFile}=await import('node:fs/promises');let authority;
 const handlers={GetDailyRewards:()=>1,ClaimDailyReward:()=>2,SpendPlayerCoins:()=>3,GrantGameplayCash:()=>4,GetPlayerXP:()=>50};
 vm.runInNewContext(await readFile(new URL('../../PlayFab/disable-legacy-economy.js',import.meta.url),'utf8'),{handlers,server:{GetTitleInternalData:()=>({Data:{SupabaseEconomyAuthority:authority}})}});
 assert.equal(handlers.GetDailyRewards(),1);assert.equal(handlers.GetPlayerXP(),50);
 authority='maintenance';assert.throws(()=>handlers.ClaimDailyReward());authority='supabase';assert.throws(()=>handlers.SpendPlayerCoins());assert.equal(handlers.GetPlayerXP(),50);
});

test('storefront URLs redirect to Vercel with payment references intact while API remains on Render',async()=>{
 const config=loadConfig({STORE_PUBLIC_URL:'https://cold-state-backend.onrender.com'});
 const server=createApp({config,logger:{error:()=>{}}});
 await new Promise(resolve=>server.listen(0,'127.0.0.1',resolve));
 const origin='http://127.0.0.1:'+server.address().port;
 try {
  for(const path of ['/?reference=cs_fixture&trxref=cs_fixture','/payment/callback?reference=cs_fixture&trxref=cs_fixture']) {
   const response=await fetch(origin+path,{redirect:'manual'});
   assert.equal(response.status,302);
   assert.equal(response.headers.get('location'),'https://store.sleepysailor.xyz/?reference=cs_fixture&trxref=cs_fixture');
  }
  const head=await fetch(origin+'/',{method:'HEAD',redirect:'manual'});assert.equal(head.status,302);assert.equal(await head.text(),'');
  const health=await fetch(origin+'/health');assert.equal(health.status,200);assert.equal((await health.json()).configured,false);
  assert.equal((await (await fetch(origin+'/api/products/cold-state')).json()).length,29);
  assert.equal((await fetch(origin+'/api/games')).status,200);
  for(const path of ['/app.js','/style.css','/portraits/switch.png'])assert.equal((await fetch(origin+path)).status,503);
 }finally{server.closeAllConnections();await new Promise(resolve=>server.close(resolve));}
});

test('store callback configuration defaults to Vercel and preserves an explicit alternate storefront',()=>{
 assert.equal(loadConfig({}).storeUrl,'https://store.sleepysailor.xyz');
 assert.equal(loadConfig({STORE_PUBLIC_URL:'https://cold-state-backend.onrender.com/'}).storeUrl,'https://store.sleepysailor.xyz');
 assert.equal(loadConfig({STORE_PUBLIC_URL:'https://staging.example.com/'}).storeUrl,'https://staging.example.com');
});
