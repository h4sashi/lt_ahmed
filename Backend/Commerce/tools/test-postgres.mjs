import EmbeddedPostgres from 'embedded-postgres';
import { mkdtemp,rm } from 'node:fs/promises';
import { tmpdir } from 'node:os';
import { join } from 'node:path';
import { createServer } from 'node:net';
import { spawn } from 'node:child_process';
import { randomBytes } from 'node:crypto';
import { migrate } from './migrate.mjs';
import { createPool } from '../services/db.mjs';
const probe=createServer();await new Promise(resolve=>probe.listen(0,'127.0.0.1',resolve));
const port=probe.address().port;await new Promise(resolve=>probe.close(resolve));
const directory=await mkdtemp(join(tmpdir(),'sleepy-economy-pg-')),password=randomBytes(24).toString('hex');
const postgres=new EmbeddedPostgres({databaseDir:directory,user:'postgres',password,port,persistent:false,
 postgresFlags:['-h','127.0.0.1','-k',directory],onLog:()=>{},onError:()=>{}});
try {
 await postgres.initialise();await postgres.start();await postgres.createDatabase('economy_tests');
 const url=`postgresql://postgres:${password}@127.0.0.1:${port}/economy_tests`;
 const pool=createPool(url);await migrate(pool);await pool.end();
 const child=spawn(process.execPath,['--test','--test-concurrency=1','tests/database.test.mjs','tests/http.test.mjs','tests/db-startup.test.mjs','tests/catalogue.test.mjs'],{stdio:'inherit',env:{...process.env,ECONOMY_TEST_DATABASE_URL:url}});
 const code=await new Promise(resolve=>child.once('exit',resolve));process.exitCode=code??1;
} finally { await postgres.stop().catch(()=>{});await rm(directory,{recursive:true,force:true}); }
