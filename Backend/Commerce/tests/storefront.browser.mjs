import assert from 'node:assert/strict';
import { chromium } from 'playwright-core';
import { readFile } from 'node:fs/promises';
import { createApp } from '../app.mjs';
const catalogue=JSON.parse(await readFile(new URL('../config/catalogue-preview.json',import.meta.url),'utf8'));
let enabled=false,delivered=false,submitted,receiptToken;const reference='cs_'+'a'.repeat(40);
const commerce={products:async()=>catalogue.map(p=>({...p,enabled:enabled&&['credits-100','bundle:covert_pack'].includes(p.id)})),recipient:async()=>({publicId:'shadow_7'}),
 checkout:async input=>{submitted=input;receiptToken=input.receiptToken;return {reference};},
 receipt:async(ref,token)=>{assert.equal(ref,reference);assert.equal(token,receiptToken);return {delivery_state:delivered?'delivered':'pending',initialization_state:'ready',authorization_url:'https://checkout.paystack.com/fixture'};}};
const server=createApp({config:{configured:true,gameId:'cold-state',paymentsEnabled:true,mode:'test'},commerce,logger:{error:()=>{}}});
await new Promise(resolve=>server.listen(0,'127.0.0.1',resolve));const origin='http://127.0.0.1:'+server.address().port;
const browser=await chromium.launch({executablePath:process.env.CHROME_PATH||'/Applications/Google Chrome.app/Contents/MacOS/Google Chrome',headless:true});
const context=await browser.newContext({viewport:{width:1440,height:1000}});const page=await context.newPage();
const consoleErrors=[];page.on('pageerror',error=>consoleErrors.push(error.message));
await page.route('https://checkout.paystack.com/**',route=>route.fulfill({status:200,contentType:'text/html',body:'<h1>Offline payment fixture</h1>'}));
try {
 await page.goto(origin);await page.locator('.product').last().waitFor();assert.equal(await page.locator('.product').count(),20);
 assert.equal(await page.locator('button[data-buy]:enabled').count(),0);
 await page.getByText('PAYSTACK TEST MODE',{exact:true}).waitFor();
 assert.equal(await page.locator('button[data-game-item]').count(),12);
 assert.equal(await page.locator('[data-sku="character:ahmed"] .price').textContent(),'FREE · INCLUDED');
 assert.equal(await page.locator('[data-sku="bundle:covert_pack"] .price').textContent(),'₦2,015');
 assert.equal(await page.locator('[data-sku="bundle:operator_pack"] .price').textContent(),'₦2,500');
 assert.equal(await page.locator('[data-sku="credits-100"] .price').textContent(),'₦2,000');
 assert.equal(await page.locator('[data-sku="bundle:covert_pack"] img').count(),2);
 const portrait=await page.request.get(origin+'/portraits/switch.png');assert.equal(portrait.status(),200);
 assert.equal((await page.request.get(origin+'/portraits/not-a-portrait.png')).status(),404);
 await page.locator('[data-game-item="character:dial"]').click();await page.getByText(/800 coins/).waitFor();await page.locator('.close').click();
 await page.screenshot({path:'/private/tmp/sleepy-economy-store-desktop.png',fullPage:true});
 await page.getByRole('button',{name:'TAKEDOWNS',exact:true}).click();assert.equal(await page.locator('.product').count(),3);
 await page.setViewportSize({width:390,height:844});await page.getByRole('button',{name:'ALL ITEMS',exact:true}).click();
 assert.equal(await page.locator('.product').count(),20);assert.equal(await page.evaluate(()=>document.documentElement.scrollWidth<=innerWidth),true);
 await page.screenshot({path:'/private/tmp/sleepy-economy-store-mobile.png',fullPage:true});
 enabled=true;await page.goto(origin);await page.locator('button[data-buy="credits-100"]:enabled').waitFor();
 await page.locator('button[data-buy="credits-100"]').click();await page.locator('#pid').fill('Shadow_7');await page.locator('#email').fill('receipt@example.invalid');await page.locator('#qty').fill('2');
 await page.getByRole('button',{name:'REVIEW PURCHASE',exact:true}).click();await page.locator('#recipient').waitFor();assert.equal(await page.locator('#recipient').textContent(),'shadow_7');
 await page.getByRole('button',{name:'CONTINUE TO PAYSTACK',exact:true}).click();await page.waitForURL('https://checkout.paystack.com/fixture');
 assert.equal(submitted.quantity,2);assert.equal(submitted.playerId,'shadow_7');assert.equal(submitted.amount,undefined);assert.equal(submitted.price,undefined);assert.match(receiptToken,/^[a-zA-Z0-9_-]{43}$/);
 delivered=true;await page.goto(origin+'/?reference='+reference);await page.getByRole('heading',{name:'Purchase delivered',exact:true}).waitFor();
 await page.locator('.close').click();await page.locator('button[data-buy="bundle:covert_pack"]').click();
 await page.locator('#pid').waitFor();assert.equal(await page.locator('#qty').count(),0);
 assert.equal(consoleErrors.length,0);console.log('PASS: Desktop/mobile layout, 20 real game products, portraits, coin/free/test prices, guest recipient review, quantity, token-protected receipt, verified delivery and permanent bundle checkout; no external payment requests.');
} finally {await browser.close();server.closeAllConnections();await new Promise(resolve=>server.close(resolve));}
