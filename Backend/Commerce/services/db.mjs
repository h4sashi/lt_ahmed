import pg from 'pg';
import { setTimeout as delay } from 'node:timers/promises';
export const createPool=connectionString=>new pg.Pool({connectionString,max:8,connectionTimeoutMillis:10000,application_name:'sleepy-sailor-commerce'});
export async function transaction(pool,work) {
 for(let attempt=0;;attempt++) {
  const client=await pool.connect();
  try {
   await client.query('BEGIN');
   await client.query("SET LOCAL statement_timeout='15s'");
   const value=await work(client);
   await client.query('COMMIT');
   return value;
  } catch(error) {
   await client.query('ROLLBACK').catch(()=>{});
   if(!['40001','40P01'].includes(error.code)||attempt>=3) throw error;
  } finally { client.release(); }
  await delay(20*2**attempt+Math.random()*20);
 }
}
export async function assertRuntimeRole(pool) {
 const {rows:[role]}=await pool.query(`SELECT r.rolsuper,r.rolbypassrls,pg_has_role(current_user,'economy_runtime','member') AS member,
  has_table_privilege(current_user,'economy.wallets','UPDATE') AS wallet_writer FROM pg_roles r WHERE r.rolname=current_user`);
 if(!role||role.rolsuper||role.rolbypassrls||!role.member||role.wallet_writer) {
  const error=Error('restricted_runtime_role_required');error.code='ECONOMY_RUNTIME_ROLE_REQUIRED';throw error;
 }
}
// Return only fixed diagnostic text. Driver messages/stacks can contain credentials.
export function databaseStartupDiagnostic(error) {
 const diagnostics=new Map([
  ['ECONOMY_RUNTIME_ROLE_REQUIRED','database_role_rejected: use the restricted economy_app login with economy_runtime membership and no direct wallet UPDATE permission'],
  ['ENETUNREACH','database_network_unreachable: on Render use the Supabase Session pooler endpoint unless direct IPv4 is enabled'],
  ['EHOSTUNREACH','database_network_unreachable: check the Supabase endpoint and network access'],
  ['ENOTFOUND','database_host_not_found: copy the exact host from Supabase Connect'],
  ['EAI_AGAIN','database_dns_unavailable: check the host and retry'],
  ['ECONNREFUSED','database_connection_refused: check the host, port and project availability'],
  ['ECONNRESET','database_connection_reset: check network access and TLS configuration'],
  ['ETIMEDOUT','database_connection_timeout: check the endpoint and Supabase network restrictions'],
  ['28P01','database_authentication_failed: check the economy_app password and pooler username suffix'],
  ['28000','database_authorization_failed: check the database login and connection settings'],
  ['3D000','database_not_found: check the database name in DATABASE_URL'],
  ['42501','database_permission_denied: check economy_runtime membership and schema permissions'],
  ['42P01','database_migrations_missing: apply the economy migrations to this database'],
  ['3F000','database_migrations_missing: apply the economy migrations to this database'],
  ['42704','database_role_or_object_missing: check that the economy migrations and runtime-role setup ran'],
  ['SELF_SIGNED_CERT_IN_CHAIN','database_certificate_untrusted: install the Supabase CA using NODE_EXTRA_CA_CERTS; keep TLS verification enabled'],
  ['DEPTH_ZERO_SELF_SIGNED_CERT','database_certificate_untrusted: install the Supabase CA using NODE_EXTRA_CA_CERTS; keep TLS verification enabled'],
  ['UNABLE_TO_VERIFY_LEAF_SIGNATURE','database_certificate_untrusted: install the Supabase CA using NODE_EXTRA_CA_CERTS; keep TLS verification enabled'],
  ['UNABLE_TO_GET_ISSUER_CERT_LOCALLY','database_certificate_untrusted: install the Supabase CA using NODE_EXTRA_CA_CERTS; keep TLS verification enabled'],
  ['ERR_TLS_CERT_ALTNAME_INVALID','database_certificate_hostname_mismatch: use the exact Supabase connection hostname'],
  ['CERT_HAS_EXPIRED','database_certificate_expired: check the server certificate and CA configuration']
 ]);
 const pending=[error],seen=new Set();
 for(let count=0;pending.length&&count<16;count++) {
  const current=pending.shift();if(!current||seen.has(current))continue;seen.add(current);
  if(diagnostics.has(current.code))return diagnostics.get(current.code);
  if(current.cause)pending.push(current.cause);
  if(Array.isArray(current.errors))pending.push(...current.errors.slice(0,16));
 }
 return 'restricted_database_role_or_connection_required: unclassified database startup failure; check endpoint, login, TLS and migrations';
}
