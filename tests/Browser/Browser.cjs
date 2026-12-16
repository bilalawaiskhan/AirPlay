const {chromium}=require('../../.local/node_modules/playwright-core');
(async()=>{
const browser=await chromium.launch({channel:'msedge',headless:true});
try{
 const capture=async(p,name)=>{
 await p.evaluate(()=>document.fonts.ready);
 await p.screenshot({path:'.local/'+name+'.jpg',quality:85});
 if(await p.evaluate(()=>document.documentElement.scrollWidth>innerWidth))throw Error(name+' overflows');
 };
 const open=async name=>{
 const p=await browser.newPage({ignoreHTTPSErrors:true,viewport:{width:name=='Admin'?1280:390,height:900}});
 p.setDefaultTimeout(9000);
 p.on('pageerror',e=>console.error(e.message));
 await p.goto('https://localhost:7265/login');
 await p.getByText('@students.au.edu.pk',{exact:true}).waitFor();
 if(name==='Admin')await capture(p,'signin');
 if(name==='Student'){
   const response=await p.request.post('https://localhost:7265/demo',{form:{name:'Student'},maxRedirects:0});
   if(!response.headers().location?.includes('error=1'))throw Error('Missing antiforgery token accepted');
 }
 await p.getByRole('button',{name,exact:true}).click();
 await p.locator('header nav').waitFor();
 return p;
 };
 const click=async(p,name)=>{
   if(['Players','Support','Announcements','Sports','Audit','Reports','Recommendations'].includes(name)&&!(await p.locator('.extra').evaluate(el=>el.open)))await p.locator('.extra summary').click();
   await p.getByRole('button',{name,exact:true}).first().click();
 };
 const fill=(p,label,value)=>p.getByLabel(label,{exact:true}).first().fill(value);
 const saved=async p=>{await p.getByText("Saved successfully.",{exact:false}).first().waitFor();await click(p,'Dismiss')};
 const rejected=async (p,action,msg)=>{
   await click(p,action);
   await p.locator('.alert').filter({hasText:msg}).waitFor();
   await click(p,'Dismiss');
   console.log('Rejected:',msg);
 };
 const a=await open('Admin');console.log('Admin dashboard');await capture(a,'desktop');
 await click(a,'Facilities');await a.locator('main summary').first().click();
 await rejected(a,'Save facility','facility name');
 await fill(a,'Name','Demo court');
 await fill(a,'Closing hour','7');
 await rejected(a,'Save facility','facility hours');
 if(await a.getByLabel('Name',{exact:true}).inputValue()!=='Demo court')throw Error('Lost venue input');
 await fill(a,'Closing hour','20');await click(a,'Save facility');await saved(a);console.log('Venue saved');
 const s=await open('Student');
 if(await s.getByRole('button',{name:'Reports',exact:true}).count())throw Error('Unexpected reports');
 await rejected(s,'Save profile','department');
 await s.locator('input[type=file]').first().setInputFiles({name:'fake.png',mimeType:'image/png',buffer:Buffer.from('wrong format')});
 await s.locator('.alert').filter({hasText:'valid RGB'}).waitFor();await click(s,'Dismiss');
 console.log('Rejected invalid PNG');
 const png=await s.screenshot({type:'png',clip:{x:0,y:0,width:100,height:100}});
 await s.locator('input[type=file]').first().setInputFiles({name:'avatar.png',mimeType:'image/png',buffer:png});
 await s.getByText('PNG ready.',{exact:false}).waitFor();await click(s,'Dismiss');console.log('PNG uploaded');
 await fill(s,'Department','CS');await fill(s,'Degree','BS');await fill(s,'Semester','17');await rejected(s,'Save profile','semester');
 await fill(s,'Semester','3');
 await fill(s,'Hours (14, 15…)','25');await rejected(s,'Save profile','whole hours');
 await fill(s,'Hours (14, 15…)','09, 15');
 await click(s,'Save profile');await saved(s);console.log('Profile saved');
 await click(s,'Dashboard');await s.locator('.finder').waitFor();await capture(s,'mobile');
 let tomorrow=new Date(Date.now()+86400000+18000000).toISOString().slice(0,10);
 await fill(s,'Play date',tomorrow);await s.getByLabel('Play date',{exact:true}).press('Tab');
 await click(s,'Morning');await click(s,'Search');await click(s,'10:00');
 await s.getByText('Review · Demo court',{exact:false}).waitFor();
 await capture(s,'calendar');console.log('Dashboard availability search and review passed');await click(s,'Submit reservation');await saved(s);console.log('Booked');
 await click(s,'Bookings');
 await fill(s,'New time (PKT)',tomorrow+'T10:05');await rejected(s,'Request change','Outside booking hours');
 await click(s,'Organize match');await rejected(s,'Publish','match title');await fill(s,'Title','Class game');await fill(s,'Capacity','11');await rejected(s,'Publish','capacity');await fill(s,'Capacity','10');await s.getByLabel('Private',{exact:true}).check();await click(s,'Publish');await saved(s);console.log('Match saved');
 await click(s,'Match chat');await rejected(s,'Send','1000 characters');await fill(s,'Message','See you tomorrow');await click(s,'Send');await saved(s);console.log('Chat saved');
 await click(s,'Teams');await s.locator('main summary').first().click();await rejected(s,'Create team','team name');await fill(s,'Name','Team Jade');await click(s,'Create team');await saved(s);console.log('Team saved');
 const t=await open('Player2');await fill(t,'Department','CS');await fill(t,'Degree','BS');await fill(t,'Semester','2');await click(t,'Save profile');await saved(t);
 await click(t,'Matches');if(await t.getByText('Class game').count())throw Error('Private match leaked');
 await click(s,'Matches');await s.getByText('Invite player',{exact:true}).click();await click(s,'Player2');await saved(s);
 await click(t,'Inbox');await click(t,'Accept');await saved(t);console.log('Private invitation accepted');
 await click(t,'Matches');await click(t,'Match chat');await t.getByText('See you tomorrow',{exact:false}).waitFor();await click(t,'Mark chat read');await saved(t);console.log('Participant chat read');
 await click(t,'Teams');await click(t,'Request membership');await saved(t);await click(s,'Teams');await s.getByText('Roster',{exact:true}).click();await click(s,'Approve');await saved(s);console.log('Team approved');
 await click(a,'Reports');await a.getByText('Confirmed · 1',{exact:false}).first().waitFor();
 for(const kind of ['CSV','Excel XML']){const download=a.waitForEvent('download');await a.getByText(kind,{exact:true}).click();const file=await download;const path=await file.path();if(!require('fs').readFileSync(path,'utf8').includes('Demo court'))throw Error('Missing court');}console.log('Reports exported');
 await a.getByText('Recommendation weights',{exact:true}).click();
 await fill(a,'Availability','101');await rejected(a,'Update weights','weights between');
 await fill(a,'Availability','25');await click(a,'Update weights');await saved(a);
 await click(a,'Facilities');await a.locator('main summary').first().click();await fill(a,'Name','Approval court');await a.getByLabel('Approval',{exact:true}).check();await click(a,'Save facility');await saved(a);
 await click(a,'Calendar');await rejected(a,'Block','reason');await fill(a,'Reason','Floor repair');await click(a,'Block');await saved(a);console.log('Closed');
 await click(a,'Reopen');await saved(a);
 await click(t,'Facilities');await click(t,'Calendar');await fill(t,'Date',tomorrow);await t.getByLabel('Date',{exact:true}).press('Tab');await click(t,'12:00 · Open');await click(t,'Submit reservation');await saved(t);
 await click(a,'Bookings');await rejected(a,'Reject','reason');await click(a,'Approve');await saved(a);console.log('Approved booking');
 await click(t,'Bookings');await click(t,'Cancel booking');await saved(t);console.log('Cancelled booking');
 await click(a,'Announcements');await rejected(a,'Publish / schedule','a title');
 await click(s,'Support');await rejected(s,'Submit privately','a subject');
 await fill(s,'Subject or reference','Test');await rejected(s,'Submit privately','details');
 await fill(s,'Details','Only for admin');await click(s,'Submit privately');await saved(s);
 await click(t,'Support');if(await t.getByText('Only for admin').count())throw Error('Private ticket leaked');
 await click(a,'Support');await a.getByText('Only for admin').waitFor();await rejected(a,'Resolve','a reply');
 await fill(a,'Reply','Reviewed');await click(a,'Resolve');await saved(a);
 await click(a,'Players');await fill(a,'Search players','Player2');await a.getByText('Account',{exact:true}).first().click();
 await fill(a,'Registration correction','xyz');await rejected(a,'Correct','numeric registration');
 await rejected(a,'Suspend','reason and valid end');
 await fill(a,'Reason','Local test restriction');await click(a,'Suspend');await saved(a);
 await t.getByText('Session ended or restricted.',{exact:false}).waitFor();
 await t.goto('https://localhost:7265/login');await click(t,'Player2');await t.locator('[role=alert]').waitFor();
 console.log('Suspension invalidated session and blocked sign-in');
 await fill(a,'Reason','Test finished');await click(a,'Reactivate');await saved(a);
 await click(t,'Player2');await t.locator('header nav').waitFor();console.log('Reactivation verified');
 const overflow=await s.evaluate(()=>document.documentElement.scrollWidth-innerWidth);
 console.log('mobile overflow',overflow);if(overflow>0)throw Error('Overflow');
 await click(s,'Sign out');await s.waitForURL('**/login');console.log('Signed out');
 }catch(e){console.error(e);for(const c of browser.contexts())for(const p of c.pages())console.log((await p.locator('body').innerText()).slice(0,600));process.exitCode=1}
 finally{await browser.close()}
})();
