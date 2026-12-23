import {chromium} from 'playwright-core';
import {mkdir,readFile} from 'node:fs/promises';
import {join} from 'node:path';
import assert from 'node:assert/strict';
const project=await readFile('../../backend/src/SupportAI.API/SupportAI.API.csproj','utf8');
const id=project.match(/<UserSecretsId>([^<]+)/)[1];
const password=JSON.parse((await readFile(join(process.env.APPDATA,'Microsoft','UserSecrets',id,'secrets.json'),'utf8')).replace(/^\uFEFF/,''))['Demo:Password'];
const dir='../../docs/screenshots';
await mkdir(dir,{recursive:true});
const browser=await chromium.launch({channel:'msedge',headless:true});
try {
 const page=await browser.newPage({viewport:{width:1366,height:900}});
 page.setDefaultTimeout(60000);
 const shot=async name=>{
   await page.locator('[role=status]').filter({hasText:'Working'}).waitFor({state:'hidden'});
   return page.screenshot({path:dir+'/'+name+'.png',fullPage:true});
 };
 const click=async text=>page.getByText(text,{exact:true}).first().click();
 let ticketId;
 const complete=process.argv.includes('--complete');
 const submit=async (button,suffix,expected)=>{
   const response=page.waitForResponse(r=>r.url().endsWith(suffix)&&r.request().method()==='POST',{timeout:80000});
   await page.getByRole('button',{name:button,exact:true}).click();
   const result=await response;
   assert.equal(result.status(),expected);
   await page.locator('[role=status]').filter({hasText:'Working'}).waitFor({state:'hidden'});
   return result;
 };
 await page.goto('http://localhost:4200');
 await page.getByText('Welcome back').waitFor();
 await shot('login');
 for(const [alias,target] of [['mira','My orders'],['agent','Ticket queue'],['admin','Knowledge base']]){
   await page.getByLabel('Email').fill(alias+'@supportai.test');
   await page.getByLabel('Password').fill(password);
   await page.getByRole('button',{name:/Sign in/}).click();
   await page.waitForURL('**/home');
   await page.locator('nav').getByText(target).click();
   await page.locator('[role=status]').filter({hasText:'Working'}).waitFor({state:'hidden'});
   if(alias==='mira'){
     await page.getByText('SA-1024',{exact:true}).waitFor();
     await page.setViewportSize({width:390,height:844});
     assert(await page.evaluate(()=>document.documentElement.scrollWidth<=innerWidth));
     await shot('orders-mobile');
     await page.setViewportSize({width:1366,height:900});
     await click('AI assistant');
     await page.getByLabel('Message',{exact:true}).fill('Check order SA-1024 and use the delayed delivery policy to explain when I can request a carrier trace.');
     const response=page.waitForResponse(r=>r.url().endsWith('/messages')&&r.request().method()==='POST',{timeout:80000});
     await click('Send ↑');
     const r=await response;
     if(r.status()===502){
       await page.getByRole('alert').filter({hasText:'unavailable'}).waitFor();
       console.log('Verified failure UI, live chat unsuccessful');
       await shot('assistant-error');
       process.exitCode=1;
     }else{
       assert.equal(r.status(),200);
       const data=await r.json();
       assert.equal(data.requestId,r.headers()['x-correlation-id']);
       console.log('Chat',data.requestId);
       await page.locator('.scroll article small').filter({hasText:'Orbit-01.pdf'}).first().waitFor();
       await shot('assistant');
       if(complete){
         assert.match(data.answer,/three|\b3\b/i);
         assert.match(data.answer,/overdue|late|delay/i);
         await page.getByLabel('Message',{exact:true}).fill('Please prepare a delivery complaint ticket for order SA-1024. My desk lamp is late. Ask staff to investigate.');
         const proposal=await (await submit('Send ↑','/messages',200)).json();
         assert.ok(proposal.draft?.id);
         await page.getByText('REVIEW BEFORE SUBMITTING').waitFor();
         await shot('review');
         ticketId=(await (await submit('Confirm ticket','/'+proposal.draft.id+'/confirm',200)).json()).id;
         assert.ok(ticketId);
         await page.getByText('Ticket created: '+ticketId,{exact:true}).waitFor();
         console.log('Customer confirmation verified',proposal.requestId);
       }
     }
   } else {
     await page.locator(alias==='admin'?'article h3':'.row').first().waitFor();
     await shot(alias);
     if(complete&&alias==='agent'){
       assert.ok(ticketId);
       const rows=page.locator('.row');
       for(let i=0;i<await rows.count();i++){
         const response=page.waitForResponse(r=>r.url().includes('/api/tickets/')&&r.request().method()==='GET');
         await rows.nth(i).click();
         if((await response).url().endsWith(ticketId))break;
       }
       await page.getByText(ticketId,{exact:true}).waitFor();
       await submit('Assign to me','/'+ticketId+'/claim',204);
       await submit('Start work','/'+ticketId+'/status',204);
       await page.getByLabel('Comment',{exact:true}).fill('Demo case reviewed. Carrier trace request recorded for follow-up.');
       await submit('Add comment','/'+ticketId+'/comments',204);
       await submit('Resolve','/'+ticketId+'/status',204);
       await page.getByRole('button',{name:'Close ticket'}).waitFor();
       await shot('resolution');
       console.log('Assigned, commented and resolved',ticketId);
     }
     if(complete&&alias==='admin'){
       await click('Agent activity');
       await page.getByText(/Local notifications/).waitFor();
       await page.getByText(/Mean chat latency/).waitFor();
     }
   }
   await click('Sign out');
   await page.waitForURL('**/login');
 }
 console.log('Edge navigation finished');
} finally {await browser.close();}
