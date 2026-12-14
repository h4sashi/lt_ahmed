import test from 'node:test';
import assert from 'node:assert/strict';
import { readFile } from 'node:fs/promises';
import catalogue from '../config/game-catalogue.json' with {type:'json'};
import { productView } from '../services/catalogue.mjs';

const config={mode:'test',economyEnabled:true,paymentsEnabled:true};
const product={sku:'bundle:covert_pack',game_id:'cold-state',name:'COVERT PACK',category:'Bundles',
 description:'SWITCH + PAPYRUS + 500 bonus coins',art:'bundle',price_kobo:'201500',coin_cost:null,
 item_grants:['bundle:covert_pack','character:switch','character:papyrus'],test_only:true,enabled:true,mapping_approved:true};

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
 assert.equal(catalogue.products.length,20);
 const offers=new Map(catalogue.products.map(p=>[p.sku,p]));
 assert.deepEqual(offers.get('bundle:covert_pack').itemGrants,['bundle:covert_pack','character:switch','character:papyrus']);
 assert.equal(offers.get('bundle:covert_pack').coinGrant,500);
 assert.deepEqual(offers.get('bundle:operator_pack').itemGrants,['bundle:operator_pack','character:kairo','character:rook']);
 assert.equal(offers.get('bundle:operator_pack').coinGrant,1000);
 assert.equal(offers.get('bundle:scout_kit').coinPrice,800);assert.equal(offers.get('bundle:scout_kit').coinGrant,100);
 assert.equal(offers.get('character:ahmed').coinPrice,0);assert.equal(offers.get('character:ahmed').priceKobo,null);
 assert.equal(offers.get('takedown:silent_approach').coinPrice,600);assert.equal(offers.get('takedown:close_quarters').coinPrice,null);
 assert.equal(catalogue.products.filter(p=>p.testOnly).length,5);
 assert.equal(offers.get('bundle:operator_pack').priceKobo,250000);
 assert.equal(offers.get('bundle:covert_pack').priceKobo,201500);
 assert.equal(offers.get('credits-100').priceKobo,200000);
 assert.ok(catalogue.products.filter(p=>p.priceKobo!==null).every(p=>p.priceKobo>=200000));
 const preview=JSON.parse(await readFile(new URL('../config/catalogue-preview.json',import.meta.url),'utf8'));
 assert.equal(preview.length,20);assert.ok(preview.every(p=>!p.enabled));
 assert.equal(preview.filter(p=>p.purchaseType==='coins').length,12);
 assert.equal(preview.filter(p=>p.purchaseType==='included').length,1);
});
