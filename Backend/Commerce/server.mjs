import { loadConfig } from './config/games.mjs';
import { createPool,assertRuntimeRole,databaseStartupDiagnostic } from './services/db.mjs';
import { Identity } from './services/identity.mjs';
import { Economy } from './services/economy.mjs';
import { Commerce } from './services/commerce.mjs';
import { Paystack } from './services/paystack.mjs';
import { Worker } from './services/fulfillment.mjs';
import { createApp } from './app.mjs';
const config=loadConfig(),pool=config.configured?createPool(config.databaseUrl):null;
if(pool) {try {await assertRuntimeRole(pool);}catch(error) {console.error('[Commerce] '+databaseStartupDiagnostic(error));await pool.end();process.exit(1);}}
const identity=new Identity(config.playfab),economy=new Economy(pool,config),commerce=new Commerce(pool,config,identity,economy);
const worker=new Worker(pool,config,new Paystack(config.paystack),economy);
const server=createApp({config,pool,identity,economy,commerce});
server.requestTimeout=15000;server.headersTimeout=10000;
server.listen(config.port,()=>console.log('[Commerce] HTTP server ready; payments='+config.paymentsEnabled+'; economy='+config.economyEnabled));
const timer=config.workerEnabled?setInterval(()=>worker.tick().catch(()=>console.error('[Commerce] worker_unavailable')),1000):null;
async function stop() { if(timer)clearInterval(timer);server.close();await pool?.end(); }
process.once('SIGTERM',stop);process.once('SIGINT',stop);
