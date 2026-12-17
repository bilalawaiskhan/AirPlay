const {chromium}=require('../../.local/node_modules/playwright-core');
const axe=require('../../.local/node_modules/axe-core');
const assert=require('node:assert/strict');
(async()=>{
 const browser=await chromium.launch({channel:'msedge',headless:true});
 const failures=new Set();
 try{
  for(const role of ['Student','Admin']){
   const p=await browser.newPage({ignoreHTTPSErrors:true,viewport:{width:390,height:850}});
   p.setDefaultTimeout(15000);
   p.on('pageerror',e=>failures.add(e.message));
   await p.goto('https://localhost:7265/');
   await p.waitForURL('**/login**');
   const scan=async name=>{
    await p.evaluate(()=>document.fonts.ready);
    for(const width of [320,390,768,1280]){
     await p.setViewportSize({width,height:850});
     const overflow=await p.evaluate(()=>document.documentElement.scrollWidth-innerWidth);
     if(overflow>0) failures.add(role+' '+name+' '+width+' overflow '+overflow);
    }
    await p.setViewportSize({width:role==='Student'?390:1280,height:850});
    const violations=await p.evaluate(async()=>{
     const result=await axe.run({runOnly:{type:'tag',values:['wcag2a','wcag2aa','wcag21a','wcag21aa']}});
     return result.violations.map(v=>v.id+' '+v.nodes.slice(0,3).map(n=>n.target.join(' ')).join(','));
    });
    for(const issue of violations) failures.add(role+' '+name+' '+issue);
   };
   if(role==='Student'){await p.addScriptTag({content:axe.source});await scan('Login');}
   await p.getByRole('button',{name:role,exact:true}).click();
   await p.locator('header nav').waitFor();
   await p.keyboard.press('Tab');
   assert.equal(await p.evaluate(()=>document.activeElement.textContent.trim()),'Skip to content');
   await p.keyboard.press('Enter');
   await p.locator('main:focus').waitFor();
   await p.addScriptTag({content:axe.source});
   const pages=['Dashboard','Facilities','Bookings','Matches','Teams','Players','Inbox','Recommendations','Announcements','Support','Profile'];
   if(role==='Admin')pages.push('Sports','Reports','Audit');
   else for(const tab of ['Sports','Reports','Audit'])assert.equal(await p.locator('header').getByText(tab,{exact:true}).count(),0);
   for(const name of pages){
    const control=p.locator('header').getByRole('button',{name:name==='Inbox'?/^Inbox,/:name,exact:true});
    if(!await control.isVisible())await p.locator('.extra summary').press('Enter');
    await control.click();
    if(name!=='Dashboard')await p.getByRole('heading',{level:1,name,exact:true}).waitFor();
    assert.equal(await p.locator('main h1').count(),1);
    await scan(name);
   }
   console.log(role,pages.length,'destinations checked');
   await p.close();
  }
  for(const failure of failures)console.error(failure);
  assert.equal(failures.size,0);
 }finally{await browser.close()}
})().catch(error=>{console.error(error);process.exitCode=1});
