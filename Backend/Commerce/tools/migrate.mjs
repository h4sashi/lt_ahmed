import { readFile,readdir } from 'node:fs/promises';
import { pathToFileURL } from 'node:url';
import { createPool,transaction } from '../services/db.mjs';
import { hash,requireThat } from '../services/core.mjs';
export async function migrate(pool) {
 await transaction(pool,async db=>{
  await db.query("SELECT pg_advisory_xact_lock(hashtext('sleepy-sailor-schema'))");
  await db.query('CREATE TABLE IF NOT EXISTS public.sleepy_economy_migrations(name text PRIMARY KEY,checksum text NOT NULL,applied_at timestamptz NOT NULL DEFAULT now())');
  await db.query('REVOKE ALL ON public.sleepy_economy_migrations FROM PUBLIC');
  for(const name of (await readdir(new URL('../migrations/',import.meta.url))).filter(n=>n.endsWith('.sql')).sort()) {
   const sql=await readFile(new URL('../migrations/'+name,import.meta.url),'utf8');
   const {rows:[old]}=await db.query('SELECT checksum FROM public.sleepy_economy_migrations WHERE name=$1',[name]);
   if(old) { requireThat(old.checksum===hash(sql),'migration_checksum_mismatch',500);continue; }
   await db.query(sql);await db.query('INSERT INTO public.sleepy_economy_migrations(name,checksum) VALUES($1,$2)',[name,hash(sql)]);
  }
 });
}
if(import.meta.url===pathToFileURL(process.argv[1]).href) {
 requireThat(process.env.MIGRATION_DATABASE_URL,'migration_database_url_required',500);
 requireThat(process.argv.includes('--apply-staging'),'pass_apply_staging_after_review',400);
 requireThat(process.env.DEPLOYMENT_ENVIRONMENT==='staging','staging_environment_required',400);
 const pool=createPool(process.env.MIGRATION_DATABASE_URL);
 try { await migrate(pool);console.log('Staging schema applied. All payments and economy authority remain disabled.'); }
 catch(error) { console.error('Migration failed:',/^[a-z_]+$/.test(error.message)?error.message:'database_error');process.exitCode=1; }
 finally { await pool.end(); }
}
