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
   const pages=role==='Admin'
    ? ['Dashboard','Facilities','Bookings','Players','Equipment','Sports','Reports','Audit','Profile']
    : ['Dashboard','Facilities','Bookings','Equipment','Profile'];
   const click=async label=>p.getByRole('button',{name:label,exact:true}).first().click();
   const saved=async()=>{
    const status=p.locator('.alert').filter({hasText:'Saved successfully.'});
    await status.getByRole('button',{name:'Dismiss'}).click();
    await status.waitFor({state:'hidden'});
   };
   if(role==='Admin')pages.push('Sports','Reports','Audit');
   else for(const tab of ['Sports','Reports','Audit'])assert.equal(await p.locator('header').getByText(tab,{exact:true}).count(),0);
   for(const name of pages){
    const control=p.locator('header').getByRole('button',{name:name==='Inbox'?/^Inbox,/:name,exact:true});
    if(!await control.isVisible())await p.locator('.extra summary').press('Enter');
    await control.click();
    if(name!=='Dashboard')await p.getByRole('heading',{level:1,name,exact:true}).waitFor();
    assert.equal(await p.locator('main h1').count(),1);
    await scan(name);
    if(role==='Student'&&name==='Matches'){
     await click('Join / waitlist');await saved();
     const upcoming=p.locator('article').filter({hasText:'Afternoon five'});
     await upcoming.locator('.tag').filter({hasText:'Joined'}).waitFor();
     const toggle=upcoming.getByRole('button',{name:'Match chat'});
     await toggle.click();
     await p.getByLabel('Message',{exact:true}).fill('Unsent draft');
     await toggle.click();await toggle.click();
     assert.equal(await p.getByLabel('Message',{exact:true}).inputValue(),'Unsent draft');
     await click('Leave');await saved();
     await upcoming.locator('.tag').filter({hasText:'Left'}).waitFor();
     await toggle.waitFor({state:'detached'});
    }
    if(name==='Matches'){
     const past=p.locator('article').filter({hasText:'Yesterday’s game'});
     await past.getByText('Roster',{exact:true}).click();
     const roster=past.locator('details').filter({hasText:'Roster'});
     for(const mark of role==='Student'?['Absent','Excused','Unrecorded','Present']:['Excused']){
      await roster.getByRole('button',{name:mark,exact:true}).first().click();
      await saved();
      await roster.locator('button:disabled').filter({hasText:mark}).first().waitFor();
     }
     await past.getByText('Record result',{exact:true}).click();
     const score=past.getByLabel('Final score',{exact:false});
     if(role==='Admin')assert.equal(await score.inputValue(),'2-2');
     await score.fill(role==='Student'?'2-2':'3-2');
     await past.getByLabel('Match notes',{exact:false}).fill('Tested after full time');
     await click('Save result');await saved();
     await past.getByText(role==='Student'?'Draw':'Blue wins',{exact:false}).waitFor();
     console.log(role,'post-match attendance and score verified');
    }
    if(role==='Student'&&name==='Inbox'){
     await click('Decline');await saved();
     await p.getByText('Received invitations',{exact:true}).click();
     await p.getByText('To you · Declined',{exact:false}).first().waitFor();
     await click('Mark all read');await saved();
     await p.getByRole('button',{name:'Inbox, 0 unread'}).waitFor();
    }
    if(role==='Admin'&&name==='Announcements'){
     await p.getByLabel('Title',{exact:true}).fill('Test announcement');
     await p.getByLabel('Body',{exact:true}).fill('Facility hours update');
     await click('Publish / schedule');await saved();
     await click('Withdraw');await saved();
     await p.getByRole('button',{name:'Withdraw',exact:true}).waitFor({state:'detached'});
    }
    if(role==='Admin'&&name==='Reports'){
     await click('Reset filters');
     await p.getByText('Bookings by day',{exact:true}).first().waitFor();
    }
   }
   console.log(role,pages.length,'destinations checked');
   await p.close();
  }
  const adminPage=await browser.newPage({ignoreHTTPSErrors:true});
  await adminPage.goto('https://localhost:7265/login');
  await adminPage.getByRole('button',{name:'Admin',exact:true}).click();
  await adminPage.locator('header nav').waitFor();
  await adminPage.locator('header').getByRole('button',{name:'Players',exact:true}).click();
  await adminPage.getByLabel('Search players').fill('Player2');
  await adminPage.getByRole('button',{name:'Search accounts'}).click();
  const target=adminPage.locator('article').filter({hasText:'Player2'}).first();
  await target.getByText('Player2',{exact:true}).waitFor();
  await target.locator('summary').filter({hasText:'Account'}).click();
  await target.getByRole('button',{name:'Authorize as Sports Court Manager'}).click();
  await adminPage.getByText('Saved successfully.',{exact:false}).waitFor();
  await adminPage.close();
  const managerPage=await browser.newPage({ignoreHTTPSErrors:true});
  await managerPage.goto('https://localhost:7265/login');
  await managerPage.getByRole('button',{name:'Player2',exact:true}).click();
  await managerPage.locator('header nav').waitFor();
  for(const name of ['Dashboard','Facilities','Bookings','Equipment','Profile'])
   await managerPage.locator('header nav').getByRole('button',{name,exact:true}).waitFor();
  for(const name of ['Players','Sports','Reports','Audit'])
   assert.equal(await managerPage.locator('header nav').getByRole('button',{name,exact:true}).count(),0);
  console.log('Admin authorization and manager dashboard verified');
  await managerPage.close();
  for(const failure of failures)console.error(failure);
  assert.equal(failures.size,0);
 }finally{await browser.close()}
})().catch(error=>{console.error(error);process.exitCode=1});
