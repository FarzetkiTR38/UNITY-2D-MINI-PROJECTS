// Exercise the delivered local gallery in the same browser used by the review hub.
const assert = require('node:assert/strict');
const { existsSync } = require('node:fs');
const { join } = require('node:path');
const { homedir } = require('node:os');
let playwright;
try {
  playwright = require('playwright');
} catch {
  playwright = require(join(homedir(), '.cache/codex-runtimes/codex-primary-runtime/dependencies/node/node_modules/playwright'));
}

async function check(browser, width) {
  const page = await browser.newPage({ viewport: { width, height: 820 } });
  const errors = [];
  page.on('pageerror', error => errors.push(error.message));
  await page.goto('http://127.0.0.1:8200/#%2Fcaptures%2FColorShift1000%2Findex.html');
  const gallery = page.frameLocator('iframe[title="Seçilen önizleme"]');
  const rows = JSON.parse(await gallery.locator('#data').textContent());
  assert.equal(rows.length, 1000);
  assert.equal(await gallery.locator('.tile').count(), 50);
  await gallery.locator('#forward').click();
  assert.match(await gallery.locator('#hero').getAttribute('src'), /0051-light\.jpg$/);
  await gallery.locator('#colors').selectOption('3');
  await gallery.locator('#search').fill('101');
  assert.equal(await gallery.locator('.tile').count(), 1);
  assert.match(await gallery.locator('#hero').getAttribute('src'), /0101-light\.jpg$/);
  await gallery.locator('#colors').selectOption('4');
  assert(await gallery.locator('#empty').isVisible());
  await gallery.locator('#search').fill('1000');
  assert.equal(await gallery.locator('.tile').count(), 1);
  await gallery.locator('[data-theme=dark]').last().click();
  await gallery.locator('#hero').evaluate(image => image.decode());
  assert.match(await gallery.locator('#source').getAttribute('href'), /1000-dark\.jpg$/);
  await gallery.locator('#mark').click();
  assert.equal(await gallery.locator('#mark').getAttribute('aria-pressed'), 'true');
  assert(await gallery.locator('html').evaluate(el => el.scrollWidth <= innerWidth + 2));
  assert.deepEqual(errors, []);
  await page.close();
}

(async () => {
  const chrome = process.env.CHROME_PATH || 'C:/Program Files/Google/Chrome/Application/chrome.exe';
  const browser = await playwright.chromium.launch(existsSync(chrome) ? { executablePath: chrome, headless: true } : { headless: true });
  try {
    for (const width of [1280, 360]) await check(browser, width);
    console.log('PASS gallery filters, native images, paging and review marks at 1280px and 360px.');
  } finally {
    await browser.close();
  }
})().catch(error => { console.error(error); process.exitCode = 1; });
