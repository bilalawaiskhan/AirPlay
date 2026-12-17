const {chromium}=require('../../.local/node_modules/playwright-core');
const assert=require('node:assert/strict');
(async()=>{
 const browser=await chromium.launch({channel:'msedge',headless:true});
 const open=async role=>{
  const p=await browser.newPage({ignoreHTTPSErrors:true,viewport:{width:1280,height:900}});
  p.setDefaultTimeout(12000);
  await p.goto('https://localhost:7265/login');
  await p.getByRole('button',{name:role,exact:true}).click();
  await p.locator('header nav').waitFor();
  return p;
 };
 const click=(p,name)=>p.getByRole('button',{name,exact:true}).first().click();
 const fill=(p,label,value)=>p.getByLabel(label,{exact:true}).first().fill(value);
 const saved=p=>p.getByText('Saved successfully.',{exact:false}).waitFor();
 try{
  const managerAccount=await open('Player2'); await managerAccount.close();
  const admin=await open('Admin');
  await click(admin,'Facilities');
  await admin.locator('details').filter({hasText:'Manage facility'}).locator('summary').click();
  await fill(admin,'Name','Futsal Office Court');
  await click(admin,'Save facility'); await saved(admin);
  await click(admin,'Players');
  await fill(admin,'Search players','Player2'); await click(admin,'Search accounts');
  const candidate=admin.locator('article').filter({hasText:'Player2'}).first();
  await candidate.locator('summary').filter({hasText:'Account'}).click();
  await candidate.getByRole('button',{name:'Authorize as Sports Court Manager'}).click(); await saved(admin);
  await click(admin,'Equipment');
  await fill(admin,'Total basketballs','1'); await click(admin,'Save inventory'); await saved(admin);
  await admin.close();

  const student=await open('Student');
  await fill(student,'Name','Test Student');
  await fill(student,'Department','Computer Science');
  await fill(student,'Degree','BS');
  await fill(student,'Semester','3');
  await fill(student,'University card number','AU-TEST-001');
  await click(student,'Save profile'); await saved(student);
  await click(student,'Dashboard');
  const date=new Date(Date.now()+86400000+18000000).toISOString().slice(0,10);
  await fill(student,'Play date',date);
  await click(student,'Search'); await click(student,'10:00');
  await click(student,'Submit reservation'); await saved(student);
  await click(student,'Bookings');
  await student.getByText('Pending',{exact:true}).first().waitFor();
  await student.getByRole('button',{name:/Submit group cards/}).click(); await saved(student);
  console.log('Student profile, university card and pending futsal pre-booking verified');

  await click(student,'Equipment');
  await click(student,'Request a basketball'); await saved(student);
  await student.locator('article').filter({hasText:'Requested'}).first().waitFor();
  await student.close();

  const manager=await open('Player2');
  await click(manager,'Bookings');
  const booking=manager.locator('article').filter({hasText:'AU-TEST-001'}).first();
  await booking.waitFor();
  await booking.getByRole('button',{name:'Verify card'}).click(); await saved(manager);
  await booking.getByRole('button',{name:'Approve'}).click();
  await manager.getByText('At least eight distinct university cards are required.',{exact:false}).waitFor();
  await click(manager,'Equipment');
  await click(manager,'Verify university card'); await saved(manager);
  await click(manager,'Record register signature'); await saved(manager);
  await click(manager,'Issue basketball'); await saved(manager);
  const issue=manager.locator('article').filter({hasText:'AU-TEST-001'}).first();
  await issue.getByRole('button',{name:'Record return'}).waitFor();
  await issue.getByRole('button',{name:'Record return'}).click(); await saved(manager);
  await issue.getByText('Returned',{exact:false}).waitFor();
  console.log('Manager card verification, futsal minimum and basketball issue/return verified');
  await manager.close();
 }finally{await browser.close()}
})().catch(error=>{console.error(error);process.exitCode=1});
