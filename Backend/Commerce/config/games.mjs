import { requireThat } from '../services/core.mjs';
export function loadConfig(env=process.env) {
 const gameId='cold-state';
 const configured=Boolean(env.DATABASE_URL&&env.PLAYFAB_TITLE_ID&&env.PLAYFAB_SECRET_KEY);
 // Preserve callbacks from deployments still configured with the former Render storefront URL.
 const previousStore=/^https:\/\/cold-state-backend\.onrender\.com\/?$/.test(env.STORE_PUBLIC_URL||'');
 const storeUrl=previousStore?'https://store.sleepysailor.xyz':(env.STORE_PUBLIC_URL||'https://store.sleepysailor.xyz').replace(/\/$/,'');
 const mode=env.PAYSTACK_MODE||'test';
 requireThat(['test','live'].includes(mode),'invalid_payment_mode',500);
 const paymentsEnabled=env.PAYMENTS_ENABLED==='true';
 const economyEnabled=env.ECONOMY_ENABLED==='true';
 const liveApproved=env.LIVE_CUTOVER_APPROVED==='true';
 requireThat(mode!=='live'||!paymentsEnabled||liveApproved,'live_payments_require_cutover_approval',500);
 if(paymentsEnabled) {
  requireThat(configured&&env.PAYSTACK_SECRET_KEY&&env.PAYSTACK_WEBHOOK_SECRET&&env.STORE_PUBLIC_URL,'payment_configuration_missing',500);
  requireThat(env.PAYSTACK_WEBHOOK_SECRET.startsWith('whsec_'),'invalid_webhook_secret',500);
  requireThat(/^https:\/\//.test(env.STORE_PUBLIC_URL),'https_store_url_required',500);
  if(/^sk_(test|live)_/.test(env.PAYSTACK_SECRET_KEY)) requireThat(env.PAYSTACK_SECRET_KEY.startsWith('sk_'+mode+'_'),'payment_key_mode_mismatch',500);
 }
 return {configured,economyEnabled,paymentsEnabled,liveApproved,mode,gameId,
  databaseUrl:env.DATABASE_URL,storeUrl,
  playfab:{titleId:env.PLAYFAB_TITLE_ID,secret:env.PLAYFAB_SECRET_KEY},
  paystack:{key:env.PAYSTACK_SECRET_KEY,webhookSecret:env.PAYSTACK_WEBHOOK_SECRET,legacyWebhook:env.PAYSTACK_LEGACY_WEBHOOK==='true'},
  port:Number(env.PORT||3000),workerEnabled:env.WORKER_ENABLED==='true'};
}
