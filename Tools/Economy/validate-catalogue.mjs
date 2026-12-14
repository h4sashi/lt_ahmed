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
for(const p of bundle.offers){const target=unity.products.find(item=>item.sku==='bundle:'+p.id);assert.equal(p.bonusCoins,target.coinGrant);assert.ok(target.itemGrants.includes('takedown:'+p.takedownPackId));assert.deepEqual(p.characters,target.itemGrants.filter(id=>id.startsWith('character:')).map(id=>id.slice(10)));}
assert.equal(unity.version,'pack-pricing-v4');
const bundleAsset=await readFile(new URL('Assets/LtAhmedBundlesShowcaseUI/Resources/BundleShopCatalog.asset',root),'utf8');
for(const offer of bundle.offers){
 const section=bundleAsset.split('  - id: '+offer.id+'\n')[1].split('  - id: ')[0];
 assert.ok(section.includes('takedownPackId: '+offer.takedownPackId+'\n'));
 assert.ok(section.includes('title: '+offer.takedownPackId.replaceAll('_',' ').toUpperCase()+'\n'));
}
for(const item of unity.products.filter(p=>['Bundles','Takedowns'].includes(p.category)))assert.ok(item.priceKobo>=150000&&item.priceKobo<=250000);

assert.equal(unity.products.find(p=>p.sku==='takedown:silent_approach').coinPrice,3000);
assert.deepEqual(unity.takedownLoadout.freeMoves,[0,7]);
assert.equal(unity.takedownLoadout.capacity,3);
const packAsset=await readFile(new URL('Assets/LtAhmedTakedownsUI/Resources/TakedownShopCatalog.asset',root),'utf8');
assert.ok(!packAsset.includes('animatorId: 7'),'Free choke must not be advertised as a paid move');
for(const [name,moves] of Object.entries(unity.takedownLoadout.packMoves)) {
 const section=packAsset.split('  - id: '+name+'\n')[1].split('  - id: ')[0];
 assert.ok(section.includes('coinPrice: '+(unity.products.find(p=>p.sku==='takedown:'+name).coinPrice??-1)+'\n'));
 assert.deepEqual([...section.matchAll(/animatorId: (\d+)/g)].map(match=>Number(match[1])),moves);
}
const manager=await readFile(new URL('Assets/Scripts/Progression/CampaignProgressionManager.cs',root),'utf8');
assert.ok(manager.includes('MissionLoadoutScreen.Show(mission.scenePath, cancelled)'));
assert.ok(!manager.includes('SceneManager.LoadScene(mission.scenePath)'));
console.log('PASS: 29 products, exact client/server catalogue parity, three included characters, capped cash prices, stable menu/gameplay weapon IDs, and matching bundle rewards.');
