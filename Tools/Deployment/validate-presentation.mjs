import assert from 'node:assert/strict';
import { readFile } from 'node:fs/promises';
const root=new URL('../../',import.meta.url),read=path=>readFile(new URL(path,root),'utf8');
const asset=await read('Assets/Resources/DeploymentCatalog.asset');
const manifest=JSON.parse(await read('Assets/Resources/EconomyCatalogue.json'));
const player=await read('Assets/Prefabs/Player.prefab');
const weapons=manifest.products.filter(item=>item.category==='Weapons');
assert.equal([...asset.matchAll(/^    id: /gm)].length,weapons.length);
for(const offer of weapons){const id=offer.sku.slice(7);assert.ok(asset.includes('    id: '+id+'\n'));assert.ok(player.includes('    id: '+id+'\n'));}
for(const match of asset.matchAll(/weapon: \{fileID: (\d+), guid: ([a-f0-9]+), type: 3\}/g)) {
 assert.ok(player.includes('&'+match[1]+'\n')||player.includes('&'+match[1]+' stripped\n'),'Referenced weapon object must exist in gameplay prefab');
 assert.ok((await read('Assets/Prefabs/Player.prefab.meta')).includes('guid: '+match[2]));
}
for(const [field,file] of Object.entries({primaryButton:'button_primary',secondaryButton:'button_secondary',tabActive:'tab_selected',tabInactive:'tab_inactive',card:'carousel_card',cardSelected:'carousel_selected_outline',panel:'purchase_panel'})) {
 const guid=(await read('Assets/LtAhmedTakedownsUI/Sprites/'+file+'.png.meta')).match(/^guid: (\w+)/m)[1];
 assert.ok(asset.includes(field+': {fileID: 21300000, guid: '+guid),'Deploy must reuse actual Shop art for '+field);
}
console.log('PASS: Shared Shop artwork, nine valid gameplay weapon references, stable equipment IDs and deployment asset bindings.');
