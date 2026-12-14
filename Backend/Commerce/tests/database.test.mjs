import test from 'node:test';
import assert from 'node:assert/strict';
import { randomUUID } from 'node:crypto';
import { fixture } from './helpers.mjs';
import { Worker } from '../services/fulfillment.mjs';
import { migrate } from '../tools/migrate.mjs';
import { readFile } from 'node:fs/promises';
import catalogue from '../config/game-catalogue.json' with {type:'json'};
const enabled=Boolean(process.env.ECONOMY_TEST_DATABASE_URL);
const dbtest=(name,fn)=>test(name,{skip:!enabled},async()=>{const f=await fixture();try{await fn(f);}finally{await f.close();}});
dbtest('migrations rerun unchanged and runtime cannot directly edit wallets, ledgers or products',async f=>{
 await migrate(f.owner);
 const {assertRuntimeRole}=await import('../services/db.mjs');await assertRuntimeRole(f.pool);await assert.rejects(assertRuntimeRole(f.owner),/restricted_runtime_role_required/);
 for(const sql of ["UPDATE economy.wallets SET balance=999",'DELETE FROM economy.wallet_transactions',"UPDATE economy.products SET enabled=true"])
  await assert.rejects(f.pool.query(sql),/permission denied/);
 await assert.rejects(f.owner.query("SET ROLE economy_runtime; UPDATE economy.players SET game_id='wrong'"),/foreign key/);
 await f.owner.query('RESET ROLE');
});
dbtest('concurrent daily, verified store, gameplay and spending total 800 with four receipts; replays grant nothing',async f=>{
 await f.owner.query('UPDATE economy.reward_state SET total_claims=5 WHERE player_id=$1',[f.player.player_id]);
 const {reference}=await f.commerce.checkout(f.input());
 const {rows:[order]}=await f.owner.query('SELECT * FROM economy.orders WHERE reference=$1',[reference]);
 await f.worker.verify(order);
 const commands=[()=>f.economy.apply(f.player,'daily-one','daily',0),()=>f.economy.apply(f.player,'order:'+order.order_id,'store',500,[],order.order_id),
  ()=>f.economy.apply(f.player,'mission-one','gameplay',150),()=>f.economy.apply(f.player,'spend-one','spend',-200)];
 await Promise.all(commands.map(fn=>fn()));
 assert.equal((await f.economy.state(f.player)).Balance,800);
 await Promise.all(commands.map(fn=>fn()));
 assert.equal((await f.economy.state(f.player)).Balance,800);
 const count=await f.owner.query('SELECT count(*) FROM economy.wallet_transactions WHERE game_id=$1',[f.player.game_id]);assert.equal(count.rows[0].count,'4');
 assert.equal((await f.owner.query('SELECT count(*) FROM economy.reward_claims WHERE game_id=$1',[f.player.game_id])).rows[0].count,'1');
});
dbtest('simultaneous overspend rolls back ownership and ledger without negative balances',async f=>{
 const results=await Promise.allSettled([f.economy.apply(f.player,'buy-one','spend',-200,['character:test']),f.economy.apply(f.player,'buy-two','spend',-200,['weapon:test'])]);
 assert.equal(results.filter(r=>r.status==='fulfilled').length,1);assert.equal((await f.economy.state(f.player)).Balance,100);
 assert.equal((await f.economy.state(f.player)).Inventory.length,1);
 assert.equal((await f.owner.query('SELECT count(*) FROM economy.wallet_transactions WHERE game_id=$1',[f.player.game_id])).rows[0].count,'1');
});
dbtest('daily claim uses server UTC and a duplicate new ID cannot claim twice',async f=>{
 const original=await f.economy.claim(f.player,'today');assert.equal(original.ClaimedAmount,20);assert.equal(original.Balance,320);
 assert.equal((await f.economy.claim(f.player,'today')).Balance,320);await assert.rejects(f.economy.claim(f.player,'new-id'),/daily_already_claimed/);
 await f.owner.query("UPDATE economy.reward_claims SET claim_day=claim_day-3 WHERE player_id=$1",[f.player.player_id]);
 await f.owner.query("UPDATE economy.reward_state SET total_claims=7,last_claim_day=(CURRENT_TIMESTAMP AT TIME ZONE 'UTC')::date-3 WHERE player_id=$1",[f.player.player_id]);
 assert.equal((await f.economy.claim(f.player,'next-week')).ClaimedAmount,20);
});
dbtest('idempotency conflict, cross-game items, and unverified orders are rejected',async f=>{
 await f.economy.apply(f.player,'same','gameplay',25);
 await assert.rejects(f.economy.apply(f.player,'same','gameplay',50),/operation_conflict/);
 await assert.rejects(f.economy.apply(f.player,'foreign','spend',-1,['other-game-item']),/invalid_item/);
 const {reference}=await f.commerce.checkout(f.input());const {rows:[o]}=await f.owner.query('SELECT * FROM economy.orders WHERE reference=$1',[reference]);
 await assert.rejects(f.economy.apply(f.player,'order:'+o.order_id,'store',500,[],o.order_id),/order_not_deliverable/);
});
dbtest('bundle cost, bonus and all grants commit together and require the gross price',async f=>{
 const state=await f.economy.purchase(f.player,'bundle-buy','bundle');assert.equal(state.Balance,150);assert.deepEqual(state.Inventory,['character:test','weapon:test']);
 assert.equal((await f.economy.purchase(f.player,'bundle-buy','bundle')).Balance,150);
 await assert.rejects(f.economy.purchase(f.player,'bundle-buy','item'),/operation_conflict/);
 await assert.rejects(f.economy.purchase(f.player,'second-bundle','bundle'),/insufficient_or_excess_balance/);
});
dbtest('checkout retries use the same order; price injection is ignored; reservations block overlapping grants',async f=>{
 const input=f.input('item');input.amount=1;const a=await f.commerce.checkout(input),b=await f.commerce.checkout(input);assert.equal(a.reference,b.reference);
 const receipt=await f.commerce.receipt(a.reference,input.receiptToken);assert.equal(receipt.amount_kobo,'100000');
 await assert.rejects(f.commerce.checkout({...input,quantity:2}),/checkout_conflict/);
 await assert.rejects(f.commerce.checkout(f.input('bundle')),/item_reserved/);
 await assert.rejects(f.economy.purchase(f.player,'reserved','item'),/item_reserved/);
 await assert.rejects(f.commerce.receipt(a.reference,'wrong-token'),/order_not_found/);
});
dbtest('payment verification checks amount, currency, mode and reference; valid repeated workers deliver once',async f=>{
 const input=f.input(),{reference}=await f.commerce.checkout(input);const {rows:[order]}=await f.owner.query('SELECT * FROM economy.orders WHERE reference=$1',[reference]);
 for(const patch of [{amount:1},{currency:'USD'},{domain:'live'},{reference:'wrong'}]) {
  const provider={verify:async()=>({...await f.provider.verify(reference),...patch})};
  await assert.rejects(new Worker(f.pool,f.config,provider,f.economy).verify(order),/payment_mismatch/);
 }
 await f.worker.verify(order);
 const newer=new Worker(f.pool,f.config,f.provider,f.economy);
 await Promise.all([f.worker.perform({kind:'fulfill',order_id:order.order_id}),newer.perform({kind:'fulfill',order_id:order.order_id})]);
 assert.equal((await f.economy.state(f.player)).Balance,800);
 assert.equal((await f.commerce.receipt(reference,input.receiptToken)).delivery_state,'delivered');
});
dbtest('duplicate and reordered webhooks are durable; disputes hold further delivery for review',async f=>{
 await f.commerce.recordEvent({event:'transfer.success',data:{id:99}},'unrelated');
 const {rows:[unknown]}=await f.owner.query("SELECT event_key FROM economy.webhook_events WHERE event_type='transfer.success' ORDER BY received_at DESC LIMIT 1");
 await f.worker.event({job_id:randomUUID(),event_key:unknown.event_key});
 assert.equal((await f.owner.query('SELECT review_required FROM economy.webhook_events WHERE event_key=$1',[unknown.event_key])).rows[0].review_required,true);
 const {reference}=await f.commerce.checkout(f.input());const e={event:'charge.success',data:{reference,id:7}};
 await f.commerce.recordEvent(e,'body');await f.commerce.recordEvent(e,'body2');
 assert.equal((await f.owner.query('SELECT count(*) FROM economy.webhook_events WHERE reference=$1',[reference])).rows[0].count,'1');
 const {rows:[event]}=await f.owner.query('SELECT event_key FROM economy.webhook_events WHERE reference=$1',[reference]);
 await f.worker.event({job_id:randomUUID(),event_key:event.event_key});
 await f.commerce.recordEvent({event:'refund.processed',data:{reference,id:8}},'refund');
 const {rows:[refund]}=await f.owner.query("SELECT event_key FROM economy.webhook_events WHERE reference=$1 AND event_type='refund.processed'",[reference]);
 await f.worker.event({job_id:randomUUID(),event_key:refund.event_key});
 const {rows:[order]}=await f.owner.query('SELECT * FROM economy.orders WHERE reference=$1',[reference]);assert.equal(order.delivery_state,'review');
 await f.worker.verify(order);assert.equal((await f.economy.state(f.player)).Balance,300);
});
dbtest('lease recovery retries the same order after a worker crash',async f=>{
 const input=f.input(),{reference}=await f.commerce.checkout(input);assert.equal(await f.worker.tick(),true);
 assert.ok((await f.commerce.receipt(reference,input.receiptToken)).authorization_url);
 const {rows:[o]}=await f.owner.query('SELECT * FROM economy.orders WHERE reference=$1',[reference]);await f.worker.verify(o);
 await f.owner.query("UPDATE economy.jobs SET state='working',lease_until=now()-interval '1 minute' WHERE kind='fulfill' AND order_id=$1",[o.order_id]);
 await f.worker.tick();assert.equal((await f.economy.state(f.player)).Balance,800);
});

dbtest('snapshot dry run is read-only, preserves a zero wallet and claims, reruns idempotently and reconciles exactly',async f=>{
 const {importSnapshot}=await import('../tools/import-snapshot.mjs');const {reconcile}=await import('../tools/reconcile.mjs');
 const snapshot={schema:1,gameId:f.config.gameId,titleId:f.config.playfab.titleId,mappingVersion:'reviewed-fixture-1',quarantine:[],players:[{playfabId:'IMPORTED',entityId:'IMPORTED-ENTITY',publicId:'imported',balance:0,totalClaims:0,lastClaimDay:'',inventory:['character:test'],ownershipVerified:true,sourceObject:'LtAhmedEconomyV1'}]};
 assert.equal((await importSnapshot(f.owner,snapshot)).mode,'dry-run');
 assert.equal((await f.owner.query('SELECT count(*) FROM economy.players WHERE game_id=$1',[f.config.gameId])).rows[0].count,'1');
 await importSnapshot(f.owner,snapshot,{apply:true,actor:'test-operator'});
 assert.equal((await importSnapshot(f.owner,snapshot,{apply:true})).replayed,1);
 await assert.rejects(importSnapshot(f.owner,{...snapshot,players:[{...snapshot.players[0],balance:1}]},{apply:true}),/migration_snapshot_conflict/);
 const result=await reconcile(f.owner,snapshot);assert.equal(result.actualTotal,'0');assert.deepEqual(result.discrepancyHashes,[]);assert.equal(result.extraReadyPlayers,'1');
 assert.equal((await f.owner.query('SELECT count(*) FROM economy.admin_audit WHERE game_id=$1',[f.config.gameId])).rows[0].count,'1');
 await assert.rejects(importSnapshot(f.owner,{...snapshot,players:[{...snapshot.players[0],ownershipVerified:false}]}),/ownership_review_required/);
});
dbtest('an unreviewed existing player is not given a fresh signup wallet',async f=>{
 await assert.rejects(f.economy.player({playfabId:'OLD-PLAYER',entityId:'OLD-ENTITY',publicId:'old_player',createdAt:'2020-01-01'}),/migration_required/);
 const {rows:[p]}=await f.owner.query("SELECT * FROM economy.players WHERE game_id=$1 AND playfab_id='OLD-PLAYER'",[f.config.gameId]);assert.equal(p.ready,false);
 assert.equal((await f.owner.query('SELECT count(*) FROM economy.wallets WHERE player_id=$1',[p.player_id])).rows[0].count,'0');
});
dbtest('wallet ledger and order snapshots remain immutable even through the owner tools',async f=>{
 await f.economy.apply(f.player,'ledger-entry','gameplay',25);
 await assert.rejects(f.owner.query('UPDATE economy.wallet_transactions SET delta=999 WHERE game_id=$1',[f.config.gameId]),/immutable_ledger/);
 const {reference}=await f.commerce.checkout(f.input());
 await assert.rejects(f.owner.query('UPDATE economy.orders SET amount_kobo=1 WHERE reference=$1',[reference]),/immutable_order/);
});
dbtest('workers cannot claim jobs belonging to another title',async f=>{
 const other=await fixture();try {
  const {reference}=await other.commerce.checkout(other.input());assert.equal(await f.worker.tick(),false);
  const order=(await other.owner.query('SELECT * FROM economy.orders WHERE reference=$1',[reference])).rows[0];
  await assert.rejects(f.worker.perform({kind:'initialize',order_id:order.order_id}),/order_not_found/);
 }finally{await other.close();}
});
dbtest('concurrent first login provisions one 400-coin wallet and the approved default items',async f=>{
 await f.owner.query("UPDATE economy.games SET new_accounts_after=now()-interval '1 day',default_items=ARRAY['character:test'] WHERE game_id=$1",[f.config.gameId]);
 const identity={playfabId:'NEW-PLAYER',entityId:'NEW-ENTITY',publicId:'new_player',createdAt:new Date().toISOString()};
 const [a,b]=await Promise.all([f.economy.player(identity),f.economy.player(identity)]);assert.equal(a.player_id,b.player_id);
 const state=await f.economy.state(a);assert.equal(state.Balance,400);assert.deepEqual(state.Inventory,['character:test']);
 assert.equal((await f.owner.query('SELECT count(*) FROM economy.wallet_transactions WHERE player_id=$1',[a.player_id])).rows[0].count,'1');
});

dbtest('catalogue migration aligns 29 offers, enables affordable staging products and preserves wallets on rerun',async f=>{
 const before=await f.owner.query('SELECT game_id,player_id,balance,version FROM economy.wallets ORDER BY game_id,player_id');
 await f.owner.query("UPDATE economy.games SET authority='staging' WHERE game_id='cold-state'");
 const sql=await readFile(new URL('../migrations/004_game_shop_catalogue.sql',import.meta.url),'utf8');
 await f.owner.query(sql);await f.owner.query(sql);
 const prices=await readFile(new URL('../migrations/005_test_shop_prices.sql',import.meta.url),'utf8');
 await f.owner.query(prices);await f.owner.query(prices);
 const takedowns=await readFile(new URL('../migrations/006_takedown_test_prices.sql',import.meta.url),'utf8');
 await f.owner.query(takedowns);await f.owner.query(takedowns);
 const fair=await readFile(new URL('../migrations/007_fair_value_catalogue.sql',import.meta.url),'utf8');
 await f.owner.query(fair);await f.owner.query(fair);
 const latest=await readFile(new URL('../migrations/008_loadout_website_catalogue.sql',import.meta.url),'utf8');
 await f.owner.query(latest);await f.owner.query(latest);
 const repriced=await readFile(new URL('../migrations/009_pack_pricing.sql',import.meta.url),'utf8');
 await f.owner.query(repriced);await f.owner.query(repriced);
 const coins=await readFile(new URL('../migrations/010_silent_approach_coin_price.sql',import.meta.url),'utf8');
 await f.owner.query(coins);await f.owner.query(coins);
 assert.deepEqual((await f.owner.query('SELECT game_id,player_id,balance,version FROM economy.wallets ORDER BY game_id,player_id')).rows,before.rows);
 const {rows}=await f.owner.query("SELECT * FROM economy.products WHERE game_id='cold-state' AND store_visible");
 assert.equal(rows.length,29);assert.equal(rows.filter(p=>p.enabled).length,25);
 for(const expected of catalogue.products) {
  const actual=rows.find(p=>p.sku===expected.sku);assert.ok(actual,expected.sku);
  assert.equal(actual.name,expected.name);assert.equal(actual.description,expected.description);
  assert.equal(actual.price_kobo,expected.priceKobo===null?null:String(expected.priceKobo));
  assert.equal(actual.coin_cost,expected.coinPrice===null?null:String(expected.coinPrice));
  assert.equal(actual.coin_grant,String(expected.coinGrant));assert.deepEqual(actual.item_grants,[...expected.itemGrants].sort());
  assert.equal(actual.test_only,expected.testOnly);assert.equal(actual.mapping_approved,true);
 }
 assert.equal((await f.owner.query("SELECT count(*) FROM economy.products WHERE game_id='cold-state' AND sku IN ('bundle-kairo','bundle-ahmed','takedown-quick','takedown-counter','character-ahmed','character-kairo') AND (enabled OR store_visible)")).rows[0].count,'0');
 const manual=await readFile(new URL('../deploy/pack-pricing-catalogue.sql',import.meta.url),'utf8');
 const client=await f.owner.connect();
 try {
  await client.query("UPDATE economy.games SET title_id='42891',authority='active' WHERE game_id='cold-state'");
  await assert.rejects(client.query(manual),/Expected the Cold State staging database/);
  await client.query('ROLLBACK');
  await client.query("UPDATE economy.games SET authority='staging' WHERE game_id='cold-state'");
  await client.query(manual);
  await client.query(manual);
  assert.equal((await client.query("SELECT count(*) FROM economy.products WHERE game_id='cold-state' AND store_visible AND enabled AND test_only")).rows[0].count,'25');
 } finally {await client.query('ROLLBACK');client.release();}
 assert.deepEqual((await f.owner.query('SELECT game_id,player_id,balance,version FROM economy.wallets ORDER BY game_id,player_id')).rows,before.rows);
});

dbtest('test-only products reject live checkout before creating an order or contacting a provider',async f=>{
 await f.owner.query("UPDATE economy.products SET test_only=true WHERE game_id=$1 AND sku='coins'",[f.config.gameId]);
 f.config.mode='live';f.config.liveApproved=true;
 await assert.rejects(f.commerce.checkout(f.input()),/test_product_requires_test_mode/);
 assert.equal((await f.owner.query('SELECT count(*) FROM economy.orders WHERE game_id=$1',[f.config.gameId])).rows[0].count,'0');
});

dbtest('verified Covert and Operator purchases deliver characters, matching takedown pack and bonus coins once',async f=>{
 for(const sku of ['bundle:covert_pack','bundle:operator_pack']) {
  const p=catalogue.products.find(p=>p.sku===sku);
  for(const item of p.itemGrants)await f.owner.query('INSERT INTO economy.items(game_id,item_id,kind) VALUES($1,$2,$3) ON CONFLICT DO NOTHING',[f.config.gameId,item,item.split(':')[0]]);
  await f.owner.query(`INSERT INTO economy.products(game_id,sku,name,category,description,art,price_kobo,preview_price_kobo,coin_grant,item_grants,test_only,enabled,mapping_approved)
   VALUES($1,$2,$3,'Bundles',$4,'bundle',$5,$5,$6,$7,true,true,true)`,[f.config.gameId,p.sku,p.name,p.description,p.priceKobo,p.coinGrant,[...p.itemGrants].sort()]);
  await assert.rejects(f.commerce.checkout({...f.input(sku),quantity:2}),/permanent_item_quantity/);
  const input=f.input(sku),{reference}=await f.commerce.checkout(input);
  const order=(await f.owner.query('SELECT * FROM economy.orders WHERE reference=$1',[reference])).rows[0];
  assert.equal(order.amount_kobo,String(p.priceKobo));assert.equal(order.payment_mode,'test');
  await f.worker.verify(order);
  await Promise.all([f.worker.perform({kind:'fulfill',order_id:order.order_id}),f.worker.perform({kind:'fulfill',order_id:order.order_id})]);
  const state=await f.economy.state(f.player);
  for(const item of p.itemGrants)assert.ok(state.Inventory.includes(item));
  assert.equal((await f.commerce.receipt(reference,input.receiptToken)).delivery_state,'delivered');
  const pack=catalogue.products.find(offer=>offer.sku===p.itemGrants.find(id=>id.startsWith('takedown:')));
  await f.owner.query(`INSERT INTO economy.products(game_id,sku,name,category,description,art,price_kobo,preview_price_kobo,coin_grant,item_grants,test_only,enabled,mapping_approved)
   VALUES($1,$2,$3,'Takedowns',$4,'strike',$5,$5,0,$6,true,true,true)`,[f.config.gameId,pack.sku,pack.name,pack.description,pack.priceKobo,[pack.sku]]);
  await assert.rejects(f.commerce.checkout(f.input(pack.sku)),/already_owned/);
  await assert.rejects(f.commerce.checkout(f.input(sku)),/already_owned/);
 }
 assert.equal((await f.economy.state(f.player)).Balance,800);
 assert.equal((await f.owner.query("SELECT count(*) FROM economy.wallet_transactions WHERE game_id=$1 AND source='store'",[f.config.gameId])).rows[0].count,'2');
});

dbtest('paid takedown packs charge the new website price and deliver ownership exactly once',async f=>{
 for(const sku of ['takedown:silent_approach','takedown:close_quarters','takedown:blade_work']) {
  const p=catalogue.products.find(p=>p.sku===sku);
  await f.owner.query('INSERT INTO economy.items(game_id,item_id,kind) VALUES($1,$2,$3)',[f.config.gameId,sku,'takedown']);
  await f.owner.query(`INSERT INTO economy.products(game_id,sku,name,category,description,art,price_kobo,preview_price_kobo,coin_grant,item_grants,test_only,enabled,mapping_approved)
   VALUES($1,$2,$3,'Takedowns',$4,'strike',$5,$5,0,$6,true,true,true)`,[f.config.gameId,sku,p.name,p.description,p.priceKobo,[sku]]);
  const input=f.input(sku),{reference}=await f.commerce.checkout(input);
  const order=(await f.owner.query('SELECT * FROM economy.orders WHERE reference=$1',[reference])).rows[0];
  assert.equal(order.amount_kobo,String(p.priceKobo));
  await f.worker.verify(order);
  await Promise.all([f.worker.perform({kind:'fulfill',order_id:order.order_id}),f.worker.perform({kind:'fulfill',order_id:order.order_id})]);
  assert.ok((await f.economy.state(f.player)).Inventory.includes(sku));
  assert.equal((await f.commerce.checkout(input)).reference,reference);
  await assert.rejects(f.commerce.checkout(f.input(sku)),/already_owned/);
 }
 assert.equal((await f.owner.query('SELECT count(*) FROM economy.orders WHERE game_id=$1',[f.config.gameId])).rows[0].count,'3');
 assert.equal((await f.economy.state(f.player)).Balance,300);
});

dbtest('included defaults apply to an existing account without wallet writes and cannot be resold in a bundle',async f=>{
 await f.owner.query("UPDATE economy.games SET default_items=ARRAY['character:test'] WHERE game_id=$1",[f.config.gameId]);
 const before=await f.economy.state(f.player);assert.ok(before.Inventory.includes('character:test'));
 assert.equal(before.Balance,300);assert.equal(before.Version,'0');
 await assert.rejects(f.commerce.checkout(f.input('item')),/already_owned/);
 await assert.rejects(f.commerce.checkout(f.input('bundle')),/already_owned/);
 await assert.rejects(f.economy.purchase(f.player,'free-bypass','item'),/already_owned/);
 assert.equal((await f.owner.query('SELECT count(*) FROM economy.orders WHERE game_id=$1',[f.config.gameId])).rows[0].count,'0');
});


dbtest('stale Cold State catalogue blocks new cash and coin purchases but keeps existing retries and snapshots',async f=>{
 const config={...f.config,gameId:'cold-state',playfab:{titleId:'42891'}};
 await f.owner.query("UPDATE economy.games SET title_id='42891',authority='staging',catalogue_version=$1 WHERE game_id='cold-state'",[catalogue.version]);
 const {rows:[player]}=await f.owner.query("INSERT INTO economy.players(game_id,playfab_id,entity_id,public_id,ready) VALUES('cold-state',$1,$2,$3,true) RETURNING *",[f.player.playfab_id,f.player.entity_id,f.player.public_id]);
 await f.owner.query("INSERT INTO economy.wallets(game_id,player_id,balance) VALUES('cold-state',$1,1000)",[player.player_id]);
 await f.owner.query("INSERT INTO economy.reward_state(game_id,player_id) VALUES('cold-state',$1)",[player.player_id]);
 const {Economy}=await import('../services/economy.mjs'),{Commerce}=await import('../services/commerce.mjs');
 const economy=new Economy(f.pool,config),commerce=new Commerce(f.pool,config,f.identity,economy);
 const input={...f.input('credits-100'),gameId:'cold-state'};
 const order=await commerce.checkout(input);
 const spent=await economy.purchase(player,'version-valid-spend','weapon:stornguard_axe');assert.equal(spent.Balance,700);
 await f.owner.query("UPDATE economy.games SET catalogue_version='game-shop-v2' WHERE game_id='cold-state'");
 await assert.rejects(commerce.checkout({...input,checkoutKey:f.input().checkoutKey}),/catalogue_update_required/);
 await assert.rejects(economy.purchase(player,'version-invalid-spend','weapon:razorclaw_kukri'),/catalogue_update_required/);
 assert.deepEqual(await commerce.checkout(input),order);
 assert.equal((await economy.purchase(player,'version-valid-spend','weapon:stornguard_axe')).Balance,700);
 const snapshot=(await f.owner.query('SELECT amount_kobo,coin_grant FROM economy.orders WHERE reference=$1',[order.reference])).rows[0];
 assert.equal(snapshot.amount_kobo,'10000');assert.equal(snapshot.coin_grant,'100');
 await f.owner.query("UPDATE economy.games SET catalogue_version=$1 WHERE game_id='cold-state'",[catalogue.version]);
});


dbtest('repricing a bundle preserves an existing order amount and contents without granting the newly added pack',async f=>{
 const p=catalogue.products.find(offer=>offer.sku==='bundle:covert_pack');
 for(const item of p.itemGrants)await f.owner.query('INSERT INTO economy.items(game_id,item_id,kind) VALUES($1,$2,$3)',[f.config.gameId,item,item.split(':')[0]]);
 const oldGrants=p.itemGrants.filter(item=>!item.startsWith('takedown:')).sort();
 await f.owner.query(`INSERT INTO economy.products(game_id,sku,name,category,description,art,price_kobo,preview_price_kobo,coin_grant,item_grants,test_only,enabled,mapping_approved)
  VALUES($1,$2,$3,'Bundles','Earlier contents','bundle',40000,40000,200,$4,true,true,true)`,[f.config.gameId,p.sku,p.name,oldGrants]);
 const input=f.input(p.sku),{reference}=await f.commerce.checkout(input);
 await f.owner.query('UPDATE economy.products SET price_kobo=$1,preview_price_kobo=$1,item_grants=$2 WHERE game_id=$3 AND sku=$4',[p.priceKobo,[...p.itemGrants].sort(),f.config.gameId,p.sku]);
 const order=(await f.owner.query('SELECT * FROM economy.orders WHERE reference=$1',[reference])).rows[0];
 assert.equal(order.amount_kobo,'40000');assert.deepEqual(order.item_grants,oldGrants);
 await f.worker.verify(order);await f.worker.perform({kind:'fulfill',order_id:order.order_id});
 assert.equal((await f.commerce.checkout(input)).reference,reference);
 const state=await f.economy.state(f.player);assert.equal(state.Balance,500);
 for(const item of oldGrants)assert.ok(state.Inventory.includes(item));
 assert.equal(state.Inventory.includes('takedown:close_quarters'),false);
});


dbtest('Silent Approach requires 3000 earned coins; insufficient funds do not grant the pack',async f=>{
 const p=catalogue.products.find(offer=>offer.sku==='takedown:silent_approach');
 await f.owner.query("INSERT INTO economy.items(game_id,item_id,kind) VALUES($1,$2,'takedown')",[f.config.gameId,p.sku]);
 await f.owner.query(`INSERT INTO economy.products(game_id,sku,name,category,description,art,price_kobo,preview_price_kobo,coin_grant,item_grants,coin_cost,enabled,mapping_approved,test_only)
  VALUES($1,$2,$3,'Takedowns',$4,'strike',150000,150000,0,$5,$6,true,true,true)`,[f.config.gameId,p.sku,p.name,p.description,[p.sku],p.coinPrice]);
 await assert.rejects(f.economy.purchase(f.player,'insufficient-silent',p.sku),/insufficient_or_excess_balance/);
 assert.equal((await f.economy.state(f.player)).Balance,300);
 assert.equal((await f.economy.state(f.player)).Inventory.includes(p.sku),false);
 await f.owner.query('UPDATE economy.wallets SET balance=3000 WHERE player_id=$1',[f.player.player_id]);
 const state=await f.economy.purchase(f.player,'purchase-silent',p.sku);assert.equal(state.Balance,0);assert.ok(state.Inventory.includes(p.sku));
 assert.equal((await f.economy.purchase(f.player,'purchase-silent',p.sku)).Balance,0);
});
