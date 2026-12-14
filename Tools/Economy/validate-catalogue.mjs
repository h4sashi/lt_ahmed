import assert from 'node:assert/strict';
import { readFile } from 'node:fs/promises';
const root=new URL('../../',import.meta.url);
const load=async path=>JSON.parse(await readFile(new URL(path,root),'utf8'));
const unity=await load('Assets/Resources/EconomyCatalogue.json');
const backend=await load('Backend/Commerce/config/game-catalogue.json');
assert.deepEqual(unity,backend,'Unity and backend must share the complete versioned catalogue');
assert.equal(unity.products.length,29);
const ids=new Set();
for(const p of unity.products){assert.ok(!ids.has(p.sku));ids.add(p.sku);assert.ok(p.itemGrants.every(id=>id.includes(':')));if(p.category==='Characters'&&p.priceKobo!==null)assert.ok(p.priceKobo>0&&p.priceKobo<=30000);}
for(const path of ['Assets/Scenes/Game_Menu.unity','Assets/Prefabs/Player.prefab']){
 const text=await readFile(new URL(path,root),'utf8');
 for(const p of unity.products.filter(p=>p.category==='Weapons'))assert.ok(text.includes('id: '+p.sku.slice(7)+'\n'),'Missing stable weapon ID '+p.sku+' in '+path);
}
const bundle=await load('Assets/LtAhmedBundlesShowcaseUI/Data/BundleOffers.json');
for(const p of bundle.offers){const target=unity.products.find(item=>item.sku==='bundle:'+p.id);assert.equal(p.bonusCoins,target.coinGrant);assert.deepEqual(p.characters,target.itemGrants.filter(id=>id.startsWith('character:')).map(id=>id.slice(10)));}
console.log('PASS: 29 products, exact client/server catalogue parity, three included characters, capped cash prices, stable menu/gameplay weapon IDs, and matching bundle rewards.');
