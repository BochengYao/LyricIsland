const { chromium } = require(process.env.PLAYWRIGHT_MODULE || 'playwright');
const assert = require('node:assert/strict');
const catalog = require('../data/song-effects-catalog.json');
const base = process.env.BASE_URL || 'http://127.0.0.1:3218';

(async () => {
  const browser = await chromium.launch({ headless: true, channel: 'chrome' });
  try {
    const page = await browser.newPage({ locale: 'zh-CN' });
    const errors = [], requests = [];
    page.on('pageerror', error => errors.push(error.message));
    page.on('request', request => {
      if (request.url().includes('/images/song-effects/')) requests.push(request.url());
    });
    for (const [prefix, width] of [['', 1440], ['/zh-hant', 390], ['/en', 768], ['/ja', 320]]) {
      await page.setViewportSize({ width, height: 900 });
      await page.goto(base + prefix + '/songs/', { waitUntil: 'networkidle' });
      const url = page.url();
      const rows = page.locator('#playlist ul > li[data-song-id]');
      assert.equal(await rows.count(), catalog.entries.length);
      assert.equal(await page.locator('#quiz, a[href="#quiz"], [data-preview], [data-background-effect]').count(), 0);
      assert.doesNotMatch(await page.locator('main').innerText(), /点击歌曲预览彩蛋|點擊歌曲預覽彩蛋|Click a song to preview|曲をクリックして演出をプレビュー|NAME THAT SONG/);
      assert.ok(await rows.evaluateAll(items => items.every(item =>
        item.tabIndex < 0 && !item.hasAttribute('aria-pressed') && !item.hasAttribute('role') &&
        !item.querySelector('button, a, [role="button"], [tabindex], [aria-pressed]') &&
        getComputedStyle(item).cursor !== 'pointer'
      )));
      for (const row of await rows.all()) await row.click();
      assert.equal(page.url(), url);
      assert.equal(await page.locator('dialog[open], [data-preview], canvas[data-background-effect], #playlist canvas[data-effect]').count(), 0);
      assert.deepEqual(requests, []);
    }
    assert.deepEqual(errors, []);
    console.log('Passed: all rows are static in four locales; no quiz, navigation, dialog, preview canvas or effect requests on row clicks.');
  } finally { await browser.close(); }
})().catch(error => { console.error(error); process.exit(1); });
