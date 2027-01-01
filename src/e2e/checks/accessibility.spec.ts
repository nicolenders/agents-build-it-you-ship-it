import { globSync, readFileSync } from 'node:fs';
import { relative, resolve } from 'node:path';
import { pathToFileURL } from 'node:url';
import { AxeBuilder } from '@axe-core/playwright';
import { expect, test, type Page } from '@playwright/test';
import { parse } from 'yaml';
import { openActivity, openKeyFigure, resetDemo, signInAs } from '../demo.ts';

const ROOT = resolve(import.meta.dirname, '../../..');
const RULES = ['wcag2a', 'wcag2aa', 'wcag21a', 'wcag21aa', 'wcag22aa'];

async function findings(page: Page) {
  const { violations } = await new AxeBuilder({ page }).withTags(RULES).analyze();
  return violations.map((violation) => `${violation.id}: ${violation.nodes.map((node) => node.target.join(' ')).join(', ')}`);
}

const PAGES: Record<string, (page: Page) => Promise<void>> = {
  'sign-in': async (page) => { await page.goto('/'); },
  "what's new": async (page) => { await signInAs(page, 'viewer'); await page.goto('/whats-new'); },
  overview: async (page) => { await signInAs(page, 'lead'); },
  activity: async (page) => { await signInAs(page, 'lead'); await openActivity(page, 'Prompt training'); },
  'activity with an overdue milestone': async (page) => { await signInAs(page, 'lead'); await openActivity(page, 'Meeting summaries pilot'); },
  'activity form with errors': async (page) => {
    await signInAs(page, 'lead');
    await page.goto('/activities/new');
    await page.getByRole('button', { name: 'Save activity' }).click();
    await expect(page.getByText('Enter a text')).toBeVisible();
  },
  'key figure': async (page) => { await signInAs(page, 'lead'); await openKeyFigure(page, 'People trained'); },
  'key figure with a question': async (page) => {
    await signInAs(page, 'lead');
    await openKeyFigure(page, 'People trained');
    for (const value of ['72', '75']) {
      await page.getByLabel('Result in %').fill(value);
      await page.getByRole('button', { name: 'Save result' }).click();
      await expect(page.getByText(value === '72' ? 'Result saved' : 'Replace it with')).toBeVisible();
    }
  },
};

for (const [name, open] of Object.entries(PAGES)) {
  test(`${name}: no accessibility findings, in both languages, and it fits on a phone`, async ({ page }) => {
    await resetDemo(page);
    await open(page);
    for (const language of ['English', 'Deutsch']) {
      await page.getByRole('button', { name: language }).click();
      expect(await findings(page), language).toEqual([]);
      // 320 pixels: WCAG 2.2, success criterion 1.4.10
      await page.setViewportSize({ width: 320, height: 640 });
      expect(await page.evaluate(() => document.documentElement.scrollWidth), `${language} at 320 pixels`).toBeLessThanOrEqual(320);
      await page.setViewportSize({ width: 1280, height: 720 });
    }
  });
}

test('the whole form works with the keyboard', async ({ page }) => {
  await resetDemo(page);
  await signInAs(page, 'lead');
  await openKeyFigure(page, 'People trained');
  await page.getByLabel('Month', { exact: true }).focus();
  await page.keyboard.press('Tab');
  await page.keyboard.type('72');
  await page.keyboard.press('Enter');
  await expect(page.getByText('Result saved')).toBeVisible();
  await page.keyboard.type('75');
  await page.keyboard.press('Enter');
  await expect(page.getByText('Replace it with')).toBeFocused();
  await page.keyboard.press('Tab');
  const replace = page.getByRole('button', { name: 'Replace' });
  await expect(replace).toBeFocused();
  expect(await replace.evaluate((button) => getComputedStyle(button).outlineStyle)).toBe('solid');
  await page.keyboard.press('Enter');
  await expect(page.getByRole('cell', { name: '75\u00A0%' })).toBeVisible();
});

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
