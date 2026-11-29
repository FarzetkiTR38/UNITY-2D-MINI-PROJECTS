// Verify actual on-disk gallery controls and the selected ReviewHub iframe in headless Chromium.
const path = require('node:path');
const fs = require('node:fs');
const assert = require('node:assert/strict');
const {pathToFileURL} = require('node:url');
let playwright;
try {playwright = require('playwright')} catch {
  playwright = require(path.join(require('node:os').homedir(), '.cache/codex-runtimes',
    'codex-primary-runtime/dependencies/node/node_modules/playwright'));
}
const folder = path.resolve(__dirname, '../../Captures/Shapes1000');
const file = process.argv[2] || path.join(folder, 'index.html');
const complete = !process.argv.includes('--preview');
async function verify(browser, mobile) {
  const context = await browser.newContext({viewport: mobile ? {width:360,height:780} : {width:1250,height:850}});
  const page = await context.newPage();
  const errors=[];
  page.on('pageerror',e=>errors.push(e.message));
  const url=mobile?'http://127.0.0.1:8200/#%2Fcaptures%2FShapes1000%2Findex.html':pathToFileURL(file).href;
  await page.goto(url);
  const frame=mobile?page.frameLocator('iframe[title="Seçilen önizleme"]'):page;
  const records=JSON.parse(await frame.locator('#data').textContent());
  if(complete)assert.equal(records.length,1000);
  assert.equal(await frame.locator('.tile').count(),Math.min(50,records.length));
  const last=records.at(-1);
  const ready=async()=>{await frame.locator('#hero').evaluate(im=>im.decode());};
  await ready();
  if(records.length>50){
    await frame.locator('#forward').click();
    assert.match(await frame.locator('#hero').getAttribute('src'),/0051-light\.jpg$/);
  }
  await frame.locator('#search').fill(String(last[0]));
  assert.equal(await frame.locator('.tile').count(),1);
  await frame.locator('button[data-theme=dark]').click();await ready();
  assert.match(await frame.locator('#hero').getAttribute('src'),new RegExp(String(last[0]).padStart(4,'0')+'-dark\\.jpg$'));
  await frame.locator('#mark').click();
  await frame.locator('#search').fill('');await frame.locator('#filter').selectOption('marked');
  assert.equal(await frame.locator('.tile').count(),1);assert.equal(await frame.locator('#mark').getAttribute('aria-pressed'),'true');
  await frame.locator('#mark').click();assert(await frame.locator('#empty').isVisible());
  await frame.locator('#filter').selectOption('all');await frame.locator('#search').fill('kalp');
  assert((await frame.locator('.tile').count())>=1);
  await frame.locator('#search').fill('no-such-puzzle-xyz');assert(await frame.locator('#empty').isVisible());
  await frame.locator('#search').fill('');
  const overflow=await frame.locator('html').evaluate(el=>el.scrollWidth-window.innerWidth);
  assert(overflow<=2,'horizontal overflow: '+overflow);
  assert.equal(errors.length,0,errors.join('\n'));await context.close();
}
(async()=>{
 const chrome=process.env.CHROME_PATH||'C:/Program Files/Google/Chrome/Application/chrome.exe';
 const options=fs.existsSync(chrome)?{headless:true,executablePath:chrome}:{headless:true};
 const browser=await playwright.chromium.launch(options);
 try{await verify(browser,false);await verify(browser,true);console.log('PASS: file gallery and live mobile hub, search, theme, full image, paging and review flags.')}
 finally{await browser.close()}
})().catch(err=>{console.error(err);process.exitCode=1});
