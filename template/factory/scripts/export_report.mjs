// Exports every page of a status report as a PNG of 1600 x 900 pixels.
// Usage: node factory/scripts/export_report.mjs reports/status/2027-01-29/index.html [target folder]
// Needs the packages of the user tests: cd src/e2e && npm ci && npx playwright install chromium
import { mkdirSync } from 'node:fs';
import { createRequire } from 'node:module';
import path from 'node:path';
import { pathToFileURL } from 'node:url';

const e2e = new URL('../../src/e2e/package.json', import.meta.url);
const [report, target = path.dirname(report ?? '.')] = process.argv.slice(2);
if (!report) {
  console.error('Usage: node factory/scripts/export_report.mjs <report.html> [target folder]');
  process.exit(2);
}

const { chromium } = createRequire(e2e)('@playwright/test');
// CHROMIUM_PATH uses an installed browser instead of the one that Playwright downloads.
const browser = await chromium.launch({ executablePath: process.env.CHROMIUM_PATH || undefined });
try {
  const view = await browser.newPage({ viewport: { width: 1700, height: 1000 } });
  await view.goto(pathToFileURL(path.resolve(report)).href);
  mkdirSync(target, { recursive: true });
  for (const page of await view.locator('.page').all()) {
    const name = await page.getAttribute('data-file');
    // Content must end above the footer, and nothing may be wider than the page.
    const problem = await page.evaluate(section => {
      const edge = section.getBoundingClientRect(), footer = section.querySelector('footer').getBoundingClientRect();
      if (edge.width !== 1600 || edge.height !== 900) return `is ${edge.width} x ${edge.height} pixels`;
      const outside = [...section.querySelectorAll(':scope > :not(footer), :scope > :not(footer) *')].find(element => {
        const box = element.getBoundingClientRect();
        return box.bottom > footer.top || box.right > edge.right;
      });
      return outside && `has content that does not fit: "${outside.textContent.trim().slice(0, 60)}"`;
    });
    if (problem) {
      console.error(`Page ${name} ${problem}`);
      process.exitCode = 1;
    }
    await page.screenshot({ path: path.join(target, `${name}.png`) });
    console.log(`Wrote ${path.join(target, `${name}.png`)}`);
  }
} finally {
  await browser.close();
}
