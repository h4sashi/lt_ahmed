import test from 'node:test';
import assert from 'node:assert/strict';
import { readFile } from 'node:fs/promises';
import catalogue from '../config/game-catalogue.json' with {type:'json'};
import { productView } from '../services/catalogue.mjs';

const config={mode:'test',economyEnabled:true,paymentsEnabled:true};
const product={sku:'bundle:covert_pack',game_id:'cold-state',name:'COVERT PACK',category:'Bundles',
 description:'SWITCH + PAPYRUS + 500 bonus coins',art:'bundle',catalogue_version:catalogue.version,price_kobo:'201500',coin_cost:null,
 item_grants:['bundle:covert_pack','character:switch','character:papyrus','takedown:close_quarters'],test_only:true,enabled:true,mapping_approved:true};

test('public catalogue distinguishes real money, game coins, free items and unavailable prices',()=>{
 const paid=productView(product,config);assert.equal(paid.price,2015);assert.equal(paid.purchaseType,'cash');assert.equal(paid.enabled,true);
 assert.deepEqual(paid.images,['/portraits/switch.png','/portraits/papyrus.png']);
 assert.equal(productView(product,{...config,mode:'live',liveApproved:true}).enabled,false);
 assert.equal(productView(product,{...config,paymentsEnabled:false}).enabled,false);
 assert.equal(productView(product,{...config,economyEnabled:false}).enabled,false);
 const coin=productView({...product,price_kobo:null,coin_cost:'800',test_only:false},config);
 assert.equal(coin.purchaseType,'coins');assert.equal(coin.coinPrice,800);assert.equal(coin.price,null);assert.equal(coin.enabled,false);
 assert.equal(productView({...product,price_kobo:null,coin_cost:'0'},config).purchaseType,'included');
 assert.equal(productView({...product,price_kobo:null,coin_cost:null,preview_price_kobo:'123456'},config).purchaseType,'unavailable');
});

test('exported game shop includes actual bundle contents and never sells the free character',async()=>{
 assert.equal(catalogue.products.length,29);
 const offers=new Map(catalogue.products.map(p=>[p.sku,p]));
 assert.deepEqual(offers.get('bundle:covert_pack').itemGrants,['bundle:covert_pack','character:switch','character:papyrus','takedown:close_quarters']);
 assert.equal(offers.get('bundle:covert_pack').coinGrant,200);
 assert.deepEqual(offers.get('bundle:operator_pack').itemGrants,['bundle:operator_pack','character:kairo','character:rook','takedown:blade_work']);
 assert.equal(offers.get('bundle:operator_pack').coinGrant,300);
 assert.equal(offers.get('bundle:scout_kit').coinPrice,null);assert.equal(offers.get('bundle:scout_kit').coinGrant,100);
 assert.equal(offers.get('character:ahmed').coinPrice,0);assert.equal(offers.get('character:ahmed').priceKobo,null);
 assert.equal(offers.get('takedown:silent_approach').coinPrice,3000);assert.equal(offers.get('takedown:close_quarters').coinPrice,null);
 assert.equal(catalogue.products.filter(p=>p.testOnly).length,25);
 assert.equal(offers.get('bundle:operator_pack').priceKobo,250000);
 assert.equal(offers.get('bundle:covert_pack').priceKobo,200000);
 assert.equal(offers.get('credits-100').priceKobo,10000);
 assert.ok(catalogue.products.filter(p=>p.priceKobo!==null).every(p=>p.priceKobo>=5000));
 const preview=JSON.parse(await readFile(new URL('../config/catalogue-preview.json',import.meta.url),'utf8'));
 assert.equal(preview.length,29);assert.ok(preview.every(p=>!p.enabled));
 assert.equal(preview.filter(p=>p.purchaseType==='coins').length,0);
 assert.equal(preview.filter(p=>p.purchaseType==='included').length,4);
});

test('takedown cash prices stay in the approved range with exact permanent grants and no live checkout',()=>{
 for(const [sku,price] of [['takedown:silent_approach',150000],['takedown:close_quarters',200000],['takedown:blade_work',250000]]) {
  const p=catalogue.products.find(p=>p.sku===sku);
  assert.equal(p.priceKobo,price);assert.ok(price>=150000&&price<=250000);
  assert.deepEqual(p.itemGrants,[sku]);assert.equal(p.coinGrant,0);assert.equal(p.testOnly,true);
  const row={...product,sku,price_kobo:String(price),coin_cost:p.coinPrice,item_grants:p.itemGrants};
  assert.equal(productView(row,config).price,price/100);assert.equal(productView(row,config).purchaseType,'cash');
  assert.equal(productView(row,{...config,mode:'live',liveApproved:true}).enabled,false);
  assert.equal(productView(row,config).enabled,true);assert.equal(productView(row,config).includedInBuild,false);
 }
});

test('affordable roster has exactly three included characters, eight cash prices capped at 300 naira and honest bundle value',()=>{
 const chars=catalogue.products.filter(p=>p.category==='Characters');
 assert.deepEqual(chars.filter(p=>p.coinPrice===0).map(p=>p.sku).sort(),['character:ahmed','character:dial','character:yaaz']);
 assert.equal(chars.filter(p=>p.priceKobo>0&&p.priceKobo<=30000).length,8);
 assert.equal(chars.filter(p=>p.coinPrice>0).length,2);
 const offers=new Map(catalogue.products.map(p=>[p.sku,p]));
 for(const bundle of catalogue.products.filter(p=>p.category==='Bundles')) {
  const characters=bundle.itemGrants.filter(i=>i.startsWith('character:')).map(i=>offers.get(i));
  assert.ok(characters.every(p=>p.priceKobo>0));
  const pack=bundle.itemGrants.filter(i=>i.startsWith('takedown:')).map(i=>offers.get(i));
  assert.equal(pack.length,1);assert.ok(bundle.priceKobo>=150000&&bundle.priceKobo<=250000);
  const separate=[...characters,...pack].reduce((sum,p)=>sum+p.priceKobo,0)+bundle.coinGrant*100;
  assert.ok(bundle.priceKobo<separate);assert.ok(bundle.priceKobo>=separate*.7);
 }
 const packs=catalogue.products.filter(p=>p.category==='Coins').sort((a,b)=>a.coinGrant-b.coinGrant);
 assert.ok(packs[1].priceKobo/packs[1].coinGrant<packs[0].priceKobo/packs[0].coinGrant);
 assert.ok(packs[2].priceKobo/packs[2].coinGrant<packs[1].priceKobo/packs[1].coinGrant);
 const weapons=catalogue.products.filter(p=>p.category==='Weapons');assert.equal(weapons.length,9);
 assert.equal(weapons.filter(p=>p.coinPrice===0).length,1);assert.equal(new Set(weapons.map(p=>p.storeProductId).filter(Boolean)).size,8);
});


test('old database catalogues cannot start new cash purchases, while free moves are explicit defaults',()=>{
 assert.equal(productView({...product,catalogue_version:'game-shop-v2'},config).enabled,false);
 assert.equal(productView({...product,catalogue_version:'fair-value-v1'},config).enabled,false);
 assert.equal(productView({...product,catalogue_version:'loadout-web-v2'},config).enabled,false);
 assert.equal(productView({...product,catalogue_version:'pack-pricing-v3'},config).enabled,false);
 assert.equal(productView({...product,catalogue_version:catalogue.version},config).enabled,true);
 assert.ok(catalogue.defaultItems.includes('takedown:default_stab'));
 assert.ok(catalogue.defaultItems.includes('takedown:sleeper_choke'));
 assert.deepEqual(catalogue.takedownLoadout.freeMoves,[0,7]);
 assert.deepEqual(Object.values(catalogue.takedownLoadout.packMoves).flat().sort((a,b)=>a-b),[1,2,3,4,5,6,8]);
});


test('bundle tiers pair with exact takedown packs and preserve coin bonuses at the requested cash prices',()=>{
 for(const [name,pack,price,coins] of [['scout_kit','silent_approach',150000,100],['covert_pack','close_quarters',200000,200],['operator_pack','blade_work',250000,300]]) {
  const offer=catalogue.products.find(p=>p.sku==='bundle:'+name);
  assert.equal(offer.priceKobo,price);assert.equal(offer.coinGrant,coins);
  assert.deepEqual(offer.itemGrants.filter(item=>item.startsWith('takedown:')),['takedown:'+pack]);
  assert.ok(offer.description.includes(pack.replaceAll('_',' ').toUpperCase()));
 }
});
