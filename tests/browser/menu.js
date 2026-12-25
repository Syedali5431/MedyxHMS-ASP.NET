// The menu of the staff pages on a phone and folded on a computer: names visible or readable, no hidden links in the tab order.
const { open, signIn, visit, attempt, finish } = require('./common');
const fs = require('fs'), axe = fs.readFileSync(require.resolve('axe-core/axe.min.js'), 'utf8');
(async () => {
  const browser = await open(), page = await signIn(browser, 'nurse'); await page.emulateMedia({ reducedMotion: 'reduce' });
  const links = () => page.evaluate(() => [...document.querySelectorAll('#staff-sidebar .staff-sidebar-nav > li > .staff-sidebar-link')].map(a => { const s = a.querySelector('span.flex-grow-1'), b = s.getBoundingClientRect(); return { shown: b.width > 20 && b.left >= 0, focus: getComputedStyle(a).visibility === 'visible' }; }));
  const clean = async () => { await page.evaluate(axe + ';0'); const v = await page.evaluate(() => axe.run(document, { runOnly: ['wcag2a', 'wcag2aa', 'wcag21a', 'wcag21aa', 'wcag22aa'], resultTypes: ['violations'] })); if (v.violations.length) throw new Error(v.violations.map(x => x.id + ' ' + x.nodes[0].target).join('; ')); };
  const all = async test => { const l = await links(); if (l.length < 5) throw new Error('only ' + l.length + ' links'); return l.every(test); };
  await page.setViewportSize({ width: 375, height: 800 }); await visit(page, '/Dashboard'); await page.waitForTimeout(500);
  await attempt('phone, closed menu: its links cannot be reached with the keyboard', () => all(l => !l.focus));
  await attempt('phone, closed menu: no WCAG fault', clean);
  const button = page.locator('#sidebar-master-toggle');
  await attempt('phone: a button in the top bar opens the menu', () => page.locator('#sidebar-open').click({ timeout: 4000 })); await page.waitForTimeout(500);
  await attempt('phone, open menu: every entry shows its name', () => all(l => l.focus && l.shown));
  await attempt('phone, open menu: the focus is on a visible entry', () => page.evaluate(() => { const e = document.activeElement, b = e.getBoundingClientRect(); return e.matches('.staff-sidebar-link') && document.elementFromPoint(b.left + 40, b.top + b.height / 2)?.closest('a') === e; }));
  await attempt('phone: the same button closes the menu', async () => { await page.locator('#sidebar-open').click({ timeout: 4000 }); await page.waitForTimeout(400); const shut = await all(l => !l.focus); await page.locator('#sidebar-open').click({ timeout: 4000 }); await page.waitForTimeout(400); return shut; });
  await attempt('phone, open menu: no WCAG fault', clean);
  await page.keyboard.press('Escape'); await page.waitForTimeout(500);
  await attempt('phone: Escape closes the menu and returns to the button', async () => await all(l => !l.focus) && await page.evaluate(() => document.activeElement.id === 'sidebar-open'));
  await attempt('phone: a page is reached through the menu', async () => {
    await page.locator('#sidebar-open').click({ timeout: 4000 }); await page.waitForTimeout(400);
    const link = page.locator('#staff-sidebar .staff-sidebar-nav > li > a.staff-sidebar-link:not([data-bs-toggle])').last(), href = await link.getAttribute('href');
    await Promise.all([page.waitForNavigation({ timeout: 8000 }), link.click({ timeout: 4000 })]); return new URL(page.url()).pathname.startsWith(href.split('?')[0]);
  });
  await page.setViewportSize({ width: 1440, height: 900 }); await visit(page, '/Dashboard'); await page.waitForTimeout(500);
  await attempt('computer: every entry shows its name', () => all(l => l.focus && l.shown));
  await button.click(); await page.mouse.move(900, 500); await page.waitForTimeout(500);
  await attempt('computer, folded menu: icons only, but the names stay for screen readers', async () => { if (!await all(l => l.focus && !l.shown)) return false; await clean(); });
  await page.mouse.move(20, 300); await page.waitForTimeout(500);
  await attempt('computer, folded menu: the names appear under the mouse', () => all(l => l.shown));
  await browser.close(); finish('menu');
})();
