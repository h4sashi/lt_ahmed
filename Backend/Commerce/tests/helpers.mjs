import { randomUUID,randomBytes } from 'node:crypto';
import { createPool } from '../services/db.mjs';
import { Economy } from '../services/economy.mjs';
import { Commerce } from '../services/commerce.mjs';
import { Worker } from '../services/fulfillment.mjs';
export async function fixture(balance=300,claims=0) {
 const url=process.env.ECONOMY_TEST_DATABASE_URL;
 if(!url)throw Error('Run npm run test:postgres for database tests');
 const target=new URL(url);if(target.hostname!=='127.0.0.1'||target.pathname!=='/economy_tests')throw Error('Local test database only');
 const owner=createPool(url),id=randomUUID().replaceAll('-',''),game='test-'+id;
 const runtimeUrl=new URL(url);runtimeUrl.searchParams.set('options','-c role=economy_runtime');const pool=createPool(runtimeUrl.href);
 const config={gameId:game,economyEnabled:true,paymentsEnabled:true,mode:'test',liveApproved:false,storeUrl:'https://store.example',playfab:{titleId:id},paystack:{webhookSecret:'whsec_fixture'}};
 await owner.query("INSERT INTO economy.games(game_id,title_id,name,authority) VALUES($1,$2,'Test','staging')",[game,id]);
 const {rows:[p]}=await owner.query("INSERT INTO economy.players(game_id,playfab_id,entity_id,public_id,ready) VALUES($1,'PLAYFAB-PLAYER','ENTITY-PLAYER','shadow_7',true) RETURNING *",[game]);
 await owner.query('INSERT INTO economy.wallets(game_id,player_id,balance) VALUES($1,$2,$3)',[game,p.player_id,balance]);
 await owner.query("INSERT INTO economy.reward_state(game_id,player_id,total_claims,last_claim_day) VALUES($1,$2,$3,CASE WHEN $3::bigint>0 THEN (CURRENT_TIMESTAMP AT TIME ZONE 'UTC')::date-2 ELSE NULL END)",[game,p.player_id,claims]);
 await owner.query("INSERT INTO economy.items VALUES($1,'character:test','character'),($1,'weapon:test','weapon')",[game]);
 await owner.query(`INSERT INTO economy.products(game_id,sku,name,category,description,art,price_kobo,preview_price_kobo,coin_grant,item_grants,coin_cost,enabled,mapping_approved)
  VALUES($1,'coins','Coins','Coins','Coins','coin',50000,50000,500,'{}',NULL,true,true),
  ($1,'item','Item','Characters','Item','character',100000,100000,0,ARRAY['character:test'],200,true,true),
  ($1,'bundle','Bundle','Bundles','Bundle','bundle',200000,200000,100,ARRAY['character:test','weapon:test'],250,true,true)`,[game]);
 const identity={authenticate:async()=>({playfabId:p.playfab_id,entityId:p.entity_id,publicId:p.public_id}),recipient:async(value,lookup)=>{
  const found=await lookup(value);if(!found)throw Error('player_not_found');return {playfabId:p.playfab_id,entityId:p.entity_id,publicId:p.public_id};}};
 const economy=new Economy(pool,config),commerce=new Commerce(pool,config,identity,economy);
 const provider={initialize:async order=>({authorization_url:'https://checkout.paystack.com/'+order.reference}),verify:async reference=>{
  const {rows:[o]}=await owner.query('SELECT * FROM economy.orders WHERE reference=$1',[reference]);
  return {reference,status:'success',amount:Number(o.amount_kobo),currency:o.currency,domain:'test',id:String(BigInt('0x'+randomBytes(6).toString('hex')))};
 }};
 return {owner,pool,config,player:p,identity,economy,commerce,provider,worker:new Worker(pool,config,provider,economy),
  input:(sku='coins')=>({gameId:game,playerId:'shadow_7',email:'receipt@example.invalid',quantity:1,sku,checkoutKey:randomUUID(),receiptToken:randomBytes(32).toString('base64url')}),
  close:()=>Promise.all([owner.end(),pool.end()])};
}
