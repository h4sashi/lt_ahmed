import http from 'node:http';
import { readFile } from 'node:fs/promises';
import { AppError,requireThat,hash,databaseErrors } from './services/core.mjs';
import { verifyWebhook } from './services/paystack.mjs';
import { catalogueVersion,portraitNames } from './services/catalogue.mjs';
const files={'/':'index.html','/app.js':'app.js','/style.css':'style.css','/logo.png':'logo.png'};
for(const name of portraitNames)files['/portraits/'+name+'.png']='portraits/'+name+'.png';
async function body(req,max=32768) {
 let length=0;const chunks=[];
 for await(const chunk of req) { length+=chunk.length;requireThat(length<=max,'request_too_large',413);chunks.push(chunk); }
 return Buffer.concat(chunks);
}
const json=buffer=>{try{return JSON.parse(buffer.toString('utf8'));}catch{throw new AppError('invalid_json');}};
export function createApp({config,pool,identity,economy,commerce,logger=console}) {
 const limits=new Map();
 function rate(req,route,max) {
  const bucket=Math.floor(Date.now()/60000),key=req.socket.remoteAddress+':'+route;
  if(limits.size>10000) for(const [k,v]of limits) if(v.bucket!==bucket)limits.delete(k);
  requireThat(limits.has(key)||limits.size<10000,'rate_limited',429);
  const counter=limits.get(key);const next=counter?.bucket===bucket?counter.count+1:1;
  limits.set(key,{bucket,count:next});requireThat(next<=max,'rate_limited',429);
 }
 async function player(req) {
  const match=/^Bearer ([^\s]+)$/.exec(req.headers.authorization||'');
  const verified=await identity.authenticate(match?.[1]);
  return economy.player(verified);
 }
 return http.createServer(async(req,res)=>{
  res.setHeader('Cache-Control','no-store');res.setHeader('X-Content-Type-Options','nosniff');res.setHeader('Referrer-Policy','no-referrer');
  res.setHeader('Content-Security-Policy',"default-src 'self'; img-src 'self' data:; style-src 'self' 'unsafe-inline'; frame-ancestors 'none'; base-uri 'self'; form-action 'self'");
  const send=(status,value)=>{res.writeHead(status,{'Content-Type':'application/json; charset=utf-8'});res.end(JSON.stringify(value));};
  try {
   const path=new URL(req.url,'http://localhost').pathname;
   if(req.method==='GET'&&files[path]) {
    const file=files[path],data=await readFile(new URL('./public/'+file,import.meta.url));
    res.writeHead(200,{'Content-Type':file.endsWith('.png')?'image/png':file.endsWith('.js')?'text/javascript; charset=utf-8':file.endsWith('.css')?'text/css; charset=utf-8':'text/html; charset=utf-8'});return res.end(data);
   }
   if(req.method==='GET'&&path==='/health') return send(200,{service:'Sleepy Sailor commerce',configured:config.configured,paymentsEnabled:config.paymentsEnabled,economyEnabled:config.economyEnabled,paymentMode:config.mode,workerEnabled:config.workerEnabled,catalogueVersion});
   if(req.method==='GET'&&path==='/api/games') return send(200,[{id:'cold-state',name:'Cold State',description:'Gear up. Unlock your characters. Make every encounter count.'}]);
   if(req.method==='GET'&&path==='/api/products/cold-state'&&!config.configured) return send(200,JSON.parse(await readFile(new URL('./config/catalogue-preview.json',import.meta.url),'utf8')));
   requireThat(config.configured,'service_not_configured',503);
   if(req.method==='GET'&&path==='/api/products/cold-state') return send(200,await commerce.products());
   if(req.method==='POST'&&path==='/api/player/validate') {
    rate(req,'validate',30);const input=json(await body(req));requireThat(input.gameId===config.gameId,'unknown_game',404);
    const recipient=await commerce.recipient(input.playerId);return send(200,{playerId:recipient.publicId});
   }
   if(req.method==='POST'&&path==='/api/checkout') { rate(req,'checkout',10);return send(202,await commerce.checkout(json(await body(req)))); }
   if(req.method==='GET'&&path.startsWith('/api/orders/')) {
    rate(req,'receipt',120);return send(200,await commerce.receipt(path.slice('/api/orders/'.length),req.headers.authorization?.replace(/^Bearer /,'')));
   }
   if(req.method==='POST'&&path==='/api/webhook/paystack') {
    requireThat(config.paymentsEnabled,'checkout_disabled',503);
    const raw=await body(req,262144);requireThat(verifyWebhook(raw,req.headers,config.paystack),'invalid_webhook_signature',401);
    await commerce.recordEvent(json(raw),hash(raw));return send(200,{received:true});
   }
   if(req.method==='GET'&&path==='/api/economy/state') { rate(req,'economy',120);return send(200,await economy.state(await player(req))); }
   if(req.method==='POST'&&path==='/api/economy/reward') {
    rate(req,'economy',120);const input=json(await body(req));requireThat(input.kind==='daily','reward_requires_trusted_gameplay_proof',403);
    return send(200,await economy.claim(await player(req),input.operationId));
   }
   if(req.method==='POST'&&path==='/api/economy/spend') {
    rate(req,'economy',120);const input=json(await body(req));
    // The API accepts a catalogue identifier, never a client price or arbitrary currency delta.
    requireThat(input.amount===undefined&&input.grants===undefined,'client_price_not_allowed');
    return send(200,await economy.purchase(await player(req),input.operationId,input.sku));
   }
   throw new AppError('not_found',404);
  } catch(error) {
   const known=error instanceof AppError||databaseErrors.has(error.message);
   const status=error instanceof AppError?error.status:databaseErrors.has(error.message)?409:500;
   if(!known) logger.error('[Commerce] request_failed');
   return send(status,{error:known?(error.code&&error instanceof AppError?error.code:error.message):'service_unavailable'});
  }
 });
}
