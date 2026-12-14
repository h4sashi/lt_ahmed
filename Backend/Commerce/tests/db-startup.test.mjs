import test from 'node:test';
import assert from 'node:assert/strict';
import { assertRuntimeRole,databaseStartupDiagnostic } from '../services/db.mjs';

test('startup distinguishes role rejection, authentication, network, TLS and missing migrations',async()=>{
 const allowed={rolsuper:false,rolbypassrls:false,member:true,wallet_writer:false};
 await assertRuntimeRole({query:async()=>({rows:[allowed]})});
 for(const role of [null,{...allowed,rolsuper:true},{...allowed,rolbypassrls:true},{...allowed,member:false},{...allowed,wallet_writer:true}]) {
  await assert.rejects(assertRuntimeRole({query:async()=>({rows:role?[role]:[]})}),error=>{
   assert.match(databaseStartupDiagnostic(error),/^database_role_rejected:/);return true;
  });
 }
 for(const [code,prefix] of [['28P01','database_authentication_failed'],['ENETUNREACH','database_network_unreachable'],
  ['SELF_SIGNED_CERT_IN_CHAIN','database_certificate_untrusted'],['42P01','database_migrations_missing']])
  assert.match(databaseStartupDiagnostic({code}),new RegExp('^'+prefix+':'));
});

test('nested connection errors are diagnosed without logging driver text or unknown codes',()=>{
 const sensitive='postgresql://private-user:private-password@private-host/database';
 const nested=new AggregateError([Object.assign(Error(sensitive),{code:'ENETUNREACH'})],sensitive);
 assert.match(databaseStartupDiagnostic(nested),/^database_network_unreachable:/);
 assert.match(databaseStartupDiagnostic({cause:{code:'28P01'}}),/^database_authentication_failed:/);
 for(const error of [nested,Object.assign(Error(sensitive),{code:sensitive}),null]) {
  const output=databaseStartupDiagnostic(error);
  assert.equal(output.includes(sensitive),false);assert.equal(output.includes('private-password'),false);
 }
 const circular={};circular.cause=circular;
 assert.match(databaseStartupDiagnostic(circular),/^restricted_database_role_or_connection_required:/);
});
