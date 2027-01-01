import { globSync, readFileSync } from 'node:fs';
import { relative, resolve } from 'node:path';
import { pathToFileURL } from 'node:url';
import { AxeBuilder } from '@axe-core/playwright';
import { expect, test, type Page } from '@playwright/test';
import { parse } from 'yaml';

const ROOT = resolve(import.meta.dirname, '../../..');
const RULES = ['wcag2a', 'wcag2aa', 'wcag21a', 'wcag21aa', 'wcag22aa'];

async function findings(page: Page) {
  const { violations } = await new AxeBuilder({ page }).withTags(RULES).analyze();
  return violations.map((violation) => `${violation.id}: ${violation.nodes.map((node) => node.target.join(' ')).join(', ')}`);
}

/**
 * Every page and every important state of the product, with the steps to get there. Add each new page:
 *   overview: async (page) => { await page.goto('/'); },
 */
const PAGES: Record<string, (page: Page) => Promise<void>> = {};

for (const [name, open] of Object.entries(PAGES)) {
  test(`${name}: no accessibility findings, and it fits on a phone`, async ({ page }) => {
    await open(page);
    expect(await findings(page)).toEqual([]);
    // 320 pixels: WCAG 2.2, success criterion 1.4.10
    await page.setViewportSize({ width: 320, height: 640 });
    expect(await page.evaluate(() => document.documentElement.scrollWidth)).toBeLessThanOrEqual(320);
  });
}

type KnownFinding = { path: string; rule: string };
const known = (parse(readFileSync(resolve(ROOT, 'factory/known-findings.yml'), 'utf8')) as { findings: KnownFinding[] }).findings;

for (const file of globSync('spec/requirements/*/click-dummy/*.html', { cwd: ROOT })) {
  test(`click dummy ${relative('spec/requirements', file)}: only documented findings`, async ({ page }) => {
    await page.goto(pathToFileURL(resolve(ROOT, file)).href);
    const rules = (await findings(page)).map((finding) => finding.split(':')[0]);
    // Equal, not "at most": a documented finding that is gone has to leave the list, too.
    expect(rules).toEqual(known.filter((k) => k.path === file).map((k) => k.rule));
  });
}
