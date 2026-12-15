const { chromium } = require(process.env.PLAYWRIGHT_MODULE || 'playwright');
const assert = require('node:assert/strict');
const fs = require('node:fs');
const path = require('node:path');
const catalog = require('../data/song-effects-catalog.json');
const facts = require('../data/song-effect-facts.json');
const signature = entry => `${entry.effect.type}:${[...entry.effect.assets].sort().join(',')}`;
const base = process.env.BASE_URL || 'http://127.0.0.1:3218';
const output = path.resolve(__dirname, '../.screenshots-easter-songs');

(async () => {
  fs.mkdirSync(output, { recursive: true });
  const browser = await chromium.launch({ headless: true, channel: 'chrome' });
  const context = await browser.newContext({ viewport: { width: 1440, height: 1000 }, locale: 'zh-CN' });
  const page = await context.newPage(), errors = [];
  page.on('pageerror', error => errors.push(error.message));
  await page.goto(base + '/songs/', { waitUntil: 'networkidle' });
  const rows = page.locator('[data-song-id]');
  assert.equal(await rows.count(), catalog.entries.length);
  assert.equal(await page.locator('canvas[data-effect]').count(), 0);
  for (const removed of ['我的彩蛋收集册', '让彩蛋来到网页', '复制歌名', '歌曲与歌手信息需匹配', '歌单依据 v3.7.2']) assert.ok(!(await page.locator('body').textContent()).includes(removed), `Still contains ${removed}`);
  assert.equal(await page.locator('#playlist [data-song-id] button[aria-pressed], #quiz, a[href="#quiz"]').count(), 0);
  assert.equal(await page.locator('a[href="#playlist"], a[href="#daily"], [data-solidarity-ticker]').count(), 0);
  assert.equal(await page.locator('#playlist + #daily').count(), 1);
  assert.doesNotMatch(await page.locator('main').innerText(), /01 \/ THE PLAYLIST|02 \/ A LITTLE CHANCE/);
  const featured = rows.filter({ hasText: '超级彩蛋' });
  assert.equal(await featured.count(), 4);
  assert.equal(await featured.locator('strong').filter({ hasText: /^超级彩蛋$/ }).count(), 4);
  assert.ok(await page.locator('#playlist > [role="status"]').innerText().then(text => text.includes(catalog.entries.length + ' / ' + catalog.entries.length)));
  const field = page.locator('#playlist [data-glass-host]:has(input[type=search])');
  const trigger = page.locator('#playlist button[aria-haspopup="dialog"]');
  const initial = await trigger.boundingBox();
  await page.waitForFunction(() => document.querySelector('#playlist input').closest('[data-glass-host]').offsetWidth === 48);
  await field.hover();
  await page.waitForFunction(() => document.querySelector('#playlist input').closest('[data-glass-host]').offsetWidth >= 330);
  assert.equal(await field.locator('[data-search-toggle]').count(), 0);
  assert.ok(Math.abs((await trigger.boundingBox()).x - initial.x) < 1);
  await page.mouse.move(1, 1);
  await page.waitForFunction(() => document.querySelector('#playlist input').closest('[data-glass-host]').offsetWidth === 48);
  await trigger.click();
  await page.locator('dialog[open] input[name="title"]').waitFor();
  await page.keyboard.press('Escape');
  await page.locator('dialog[open]').waitFor({ state: 'detached' });
  assert.ok(await trigger.evaluate(el => el === document.activeElement));
  assert.ok(await rows.first().evaluate(el => el.getBoundingClientRect().height <= 68));
  await page.screenshot({ path: path.join(output, 'preview-v4.png') });
  await page.screenshot({ path: path.join(output, 'desktop-v4.png'), fullPage: true });
  await page.getByRole('button', { name: '揭晓今日彩蛋', exact: true }).click();
  const firstDraw = await page.locator('#daily h3').textContent();
  await page.getByRole('button', { name: /再抽一张/ }).click();
  assert.notEqual(await page.locator('#daily h3').textContent(), firstDraw);
  assert.equal(await page.locator('#daily button').count(), 1);
  assert.equal(await page.locator('canvas[data-effect]').count(), 0);
  const search = page.locator('#playlist input[type=search]');
  await field.click();
  await page.waitForFunction(() => document.querySelector('#playlist input').closest('[data-glass-host]').offsetWidth >= 330);
  assert.equal(await search.getAttribute('placeholder'), '搜索');
  await field.locator('[data-glass-drop]:not([aria-hidden])').first().waitFor();
  assert.equal(await field.locator('[data-glass-drop]:not([aria-hidden])').count(), 3);
  await page.keyboard.press('Escape');
  assert.equal(await field.locator('[data-glass-drop]:not([aria-hidden])').count(), 0);
  await search.click();
  assert.equal(await field.locator('[data-glass-drop]:not([aria-hidden])').count(), 3);
  await search.fill('Lo');
  await page.getByRole('option', { name: /Lover Taylor Swift/ }).click();
  await page.waitForFunction(() => document.querySelector('#playlist input').value === 'Lover');
  assert.equal(await rows.count(), 1);
  await search.fill('Taylor Swift'); assert.equal(await rows.count(), 6);
  for (const [alias, canonical, count] of [['LadyGaga', 'Lady Gaga', 1], ['泰勒', 'Taylor Swift', 6], ['Wham', 'Wham!', 1]]) {
    await search.fill(alias);
    await page.getByRole('option', { name: canonical }).waitFor();
    assert.equal(await page.getByRole('option').count(), 1);
    assert.equal(await rows.count(), count);
  }
  await search.fill('超级彩蛋'); assert.equal(await rows.count(), 4);
  assert.match(await page.locator('#playlist > [role="status"]').innerText(), /^4 \/ 17/);
  for (const title of ['Poker Face', 'Vogue', 'Lover', 'You Need to Calm Down']) {
    await search.fill(title); assert.equal(await rows.count(), 1);
  }
  await search.fill('Wham'); assert.equal(await rows.count(), 1);
  await search.fill('不存在'); await page.getByRole('heading', { name: '还没找到这首歌' }).waitFor();
  await page.locator('#playlist h3 ~ button[aria-haspopup="dialog"]').click();
  await page.locator('dialog[open] button[aria-label="关闭"]').click();
  await page.getByRole('button', { name: '清空筛选', exact: true }).click();
  for (const entry of catalog.entries) assert.ok((await page.locator(`[data-song-id="${entry.id}"]`).textContent()).includes(facts[signature(entry)][0]));

  for (const width of [1440, 1024, 768, 390, 320]) {
    await page.setViewportSize({ width, height: 900 }); await page.waitForTimeout(100);
    assert.ok(await page.evaluate(() => document.documentElement.scrollWidth <= innerWidth + 1), `Overflow at ${width}`);
    if (width === 320) {
      await field.click();
      await page.waitForFunction(() => document.querySelector('#playlist input').closest('[data-glass-host]').offsetWidth > 150);
      const choices = page.locator('[data-search-categories] button');
      assert.equal(await choices.count(), 3);
      assert.ok(await choices.evaluateAll(items => items.every(b => b.offsetWidth === 48 && b.offsetHeight === 48 && b.offsetTop === items[0].offsetTop)));
      await page.keyboard.press('Escape');
      assert.equal(await choices.count(), 0);
    }
    assert.ok(await rows.first().evaluate(el => el.getBoundingClientRect().height <= 80));
    await page.evaluate(() => { document.activeElement?.blur(); scrollTo({ top: 0, behavior: 'instant' }); });
    await page.waitForTimeout(100);
    await page.screenshot({ path: path.join(output, `v4-${width}.png`), fullPage: true });
  }
  for (const [prefix, lang] of [['/en', 'en'], ['/zh-hant', 'zh-Hant'], ['/ja', 'ja']]) {
    await page.goto(base + prefix + '/songs/', { waitUntil: 'networkidle' });
    assert.equal(await page.locator('html').getAttribute('lang'), lang);
    assert.equal(await rows.count(), catalog.entries.length);
    assert.equal(await page.locator('canvas[data-effect]').count(), 0);
    assert.ok(await page.evaluate(() => document.documentElement.scrollWidth <= innerWidth + 1), `Overflow in ${lang}`);
  }
  // Optional browser storage is no longer part of the page at all.
  const noStorage = await browser.newContext({ locale: 'zh-CN' });
  await noStorage.addInitScript(() => Object.defineProperty(window, 'localStorage', { get() { throw new Error('Storage blocked'); } }));
  const fallback = await noStorage.newPage();
  await fallback.goto(base + '/songs/', { waitUntil: 'networkidle' });
  await fallback.locator('#playlist [data-glass-host]:has(input[type=search])').click();
  await fallback.locator('#playlist input[type=search]').fill('Vogue');
  assert.equal(await fallback.locator('[data-song-id]').count(), 1);
  await fallback.locator('#daily button').click();
  await fallback.locator('#daily h3').waitFor();
  assert.deepEqual(errors, []);
  await browser.close();
  console.log('Passed: static songs, playlist before draw, search and counts, nomination dialog, draw, four locales, responsive layouts, blocked storage.');
})().catch(error => { console.error(error); process.exit(1); });
