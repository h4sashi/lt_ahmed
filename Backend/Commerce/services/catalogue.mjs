import catalogue from '../config/game-catalogue.json' with {type:'json'};
import { safeInteger } from './core.mjs';

export const catalogueVersion=catalogue.version;
export const portraitNames=new Set(catalogue.products.flatMap(p=>p.itemGrants)
 .filter(item=>item.startsWith('character:')).map(item=>item.slice('character:'.length)));

export function productView(p,config) {
 const price=p.price_kobo==null?null:safeInteger(p.price_kobo)/100;
 const coinPrice=p.coin_cost==null?null:safeInteger(p.coin_cost);
 const purchaseType=price!==null?'cash':coinPrice===0?'included':coinPrice!==null?'coins':'unavailable';
 const testOnly=p.test_only===true;
 return {id:p.sku,gameId:p.game_id,name:p.name,cat:p.category,desc:p.description,art:p.art,
  price,coinPrice,purchaseType,testOnly,paymentMode:config.mode,
  images:(p.item_grants||[]).filter(item=>item.startsWith('character:')&&portraitNames.has(item.slice(10)))
   .map(item=>'/portraits/'+item.slice(10)+'.png'),
  enabled:purchaseType==='cash'&&config.economyEnabled&&config.paymentsEnabled&&p.enabled&&p.mapping_approved&&(!testOnly||config.mode==='test')};
}
