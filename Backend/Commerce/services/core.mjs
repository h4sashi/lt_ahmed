import { createHash, timingSafeEqual } from 'node:crypto';
export class AppError extends Error {
 constructor(code,status=400) { super(code); this.code=code; this.status=status; }
}
export function requireThat(condition,code,status=400) { if(!condition) throw new AppError(code,status); }
export function canonical(value) {
 if(Array.isArray(value)) return '['+value.map(canonical).join(',')+']';
 if(value && typeof value==='object') return '{'+Object.keys(value).sort().map(k=>JSON.stringify(k)+':'+canonical(value[k])).join(',')+'}';
 return JSON.stringify(value);
}
export const hash=value=>createHash('sha256').update(value).digest('hex');
export const digest=value=>hash(canonical(value));
export function equalSecret(a,b) {
 if(typeof a!=='string'||typeof b!=='string') return false;
 return timingSafeEqual(createHash('sha256').update(a).digest(),createHash('sha256').update(b).digest());
}
export function operationId(value) { requireThat(typeof value==='string' && /^[a-zA-Z0-9:_-]{1,128}$/.test(value),'invalid_operation_id'); return value; }
export function publicId(value) { requireThat(typeof value==='string' && /^[a-zA-Z0-9_]{3,20}$/.test(value.trim()),'invalid_player_id'); return value.trim().toLowerCase(); }
export function integer(value,min=0,max=2147483647) { requireThat(Number.isSafeInteger(value)&&value>=min&&value<=max,'invalid_integer'); return value; }
export function safeInteger(value) { const n=Number(value); requireThat(Number.isSafeInteger(n),'integer_overflow',500); return n; }
export async function upstream(url,options={}) {
 try {
  const response=await fetch(url,{...options,signal:AbortSignal.timeout(10000)});
  const value=await response.json();
  if(!response.ok) throw new AppError('upstream_rejected',502);
  return value;
 } catch(error) {
  if(error instanceof AppError) throw error;
  throw new AppError('upstream_unavailable',503);
 }
}
export const databaseErrors = new Set(['economy_disabled','player_not_found','migration_required','operation_conflict','player_already_initialized','invalid_item','already_owned','item_reserved','daily_already_claimed','order_not_deliverable','insufficient_or_excess_balance']);
