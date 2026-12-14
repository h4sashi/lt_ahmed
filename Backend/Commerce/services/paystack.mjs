import { createHmac,timingSafeEqual } from 'node:crypto';
import { requireThat,upstream } from './core.mjs';
const match=(actual,expected)=>typeof actual==='string'&&/^[a-f0-9]{128}$/.test(actual)&&timingSafeEqual(Buffer.from(actual,'hex'),expected);
export function verifyWebhook(body,headers,config,seconds=Math.floor(Date.now()/1000)) {
 const header=headers['paystack-signature'];
 if(typeof header==='string'&&config.webhookSecret) {
  const fields=header.split(',').map(s=>s.trim()),times=fields.filter(s=>s.startsWith('t='));
  if(times.length!==1||!/^t=\d+$/.test(times[0])) return false;
  const time=times[0].slice(2);if(!Number.isSafeInteger(Number(time))||Math.abs(seconds-Number(time))>300) return false;
  const expected=createHmac('sha512',config.webhookSecret).update(time+'.').update(body).digest();
  return fields.filter(s=>s.startsWith('v1=')).some(s=>match(s.slice(s.indexOf(':')+1),expected));
 }
 // An invalid new signature never falls back to the legacy header.
 if(header!==undefined||!config.legacyWebhook||!config.key) return false;
 return match(headers['x-paystack-signature'],createHmac('sha512',config.key).update(body).digest());
}
export class Paystack {
 constructor(config,request=upstream) { this.config=config;this.request=request; }
 async call(path,body) {
  const value=await this.request('https://api.paystack.co'+path,{method:body?'POST':'GET',
   headers:{Authorization:'Bearer '+this.config.key,'Content-Type':'application/json'},...(body?{body:JSON.stringify(body)}:{})});
  requireThat(value.status===true&&value.data,'payment_provider_rejected',502);return value.data;
 }
 initialize(order,callback) { return this.call('/transaction/initialize',{reference:order.reference,email:order.receipt_email,
  amount:String(order.amount_kobo),currency:order.currency,callback_url:callback}); }
 verify(reference) { return this.call('/transaction/verify/'+encodeURIComponent(reference)); }
}
export function verifyTransaction(order,payment) {
 requireThat(payment&&payment.reference===order.reference&&payment.status==='success'&&
  Number.isSafeInteger(payment.amount)&&String(payment.amount)===String(order.amount_kobo)&&payment.currency===order.currency&&
  payment.domain===order.payment_mode&&payment.id!==undefined&&(typeof payment.id==='string'||Number.isSafeInteger(payment.id))&&/^\d+$/.test(String(payment.id)),'payment_mismatch',409);
 return String(payment.id);
}
