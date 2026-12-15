const { chromium } = require(process.env.PLAYWRIGHT_MODULE || 'playwright');
const assert = require('node:assert/strict');
const base = process.env.BASE_URL || 'http://127.0.0.1:3218';

(async () => {
  const browser = await chromium.launch({ headless: true, channel: 'chrome' });
  try {
    const page = await browser.newPage({ locale: 'zh-CN', reducedMotion: 'reduce' });
    const errors = [];
    page.on('pageerror', error => errors.push(error.message));
    for (const width of [1440, 390, 320]) {
      await page.setViewportSize({ width, height: 900 });
      await page.goto(base + '/songs/', { waitUntil: 'networkidle' });
      const search = page.locator('#playlist input[type="search"]');
      await search.focus();
      await page.keyboard.press('Tab');
      const sleeve = page.locator('#daily button');
      assert.ok(await sleeve.evaluate(el => el === document.activeElement), 'Static rows must not add tab stops.');
      // Global reduced-motion styles use 0.01ms; Chrome serializes this as 1e-05s.
      assert.ok(await sleeve.evaluate(el => parseFloat(getComputedStyle(el).transitionDuration) <= 1e-5));
      await page.keyboard.press('Enter');
      await page.locator('#daily h3').waitFor();
      assert.equal(await page.locator('#daily h3').evaluate(el => getComputedStyle(el.parentElement).animationName), 'none');
      const first = await page.locator('#daily h3').innerText();
      await page.locator('#daily button').press('Enter');
      assert.notEqual(await page.locator('#daily h3').innerText(), first);
      assert.ok(await page.evaluate(() => document.documentElement.scrollWidth <= innerWidth + 1));
    }
    assert.deepEqual(errors, []);
    console.log('Passed: keyboard reaches draw directly after search, repeat draws work, reduced motion is respected on desktop and mobile.');
  } finally { await browser.close(); }
})().catch(error => { console.error(error); process.exit(1); });
