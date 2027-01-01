import { globSync, readFileSync } from 'node:fs';
import { resolve } from 'node:path';
import { expect } from '@playwright/test';
import { signInAs } from '../demo.ts';
import { Given, Then, When } from './world.ts';

const FOLDER = resolve(import.meta.dirname, '../../../docs/releases');

/** All versions in the repository, the newest first. */
const versions = () =>
  globSync('*.*.en.md', { cwd: FOLDER }).map((file) => file.replace('.en.md', '')).sort((a, b) => b.localeCompare(a, 'en', { numeric: true }));

// REQ-011-AC1
When('I open the page "What\'s new"', async ({ page }) => {
  if (page.url() === 'about:blank') await signInAs(page, 'viewer');
  await page.getByRole('link', { name: "What's new" }).click();
});

Then('I see the newest version first', async ({ page }) => {
  await expect(page.getByRole('heading', { level: 2 })).toHaveText(versions().map((version) => `Version ${version}`));
});

// REQ-011-AC2
Given('the release notes of the newest version name a change', ({ world }) => {
  const notes = readFileSync(resolve(FOLDER, `${versions()[0]}.en.md`), 'utf8');
  world.changes = notes.split('\n').filter((line) => line.startsWith('- ')).map((line) => line.slice(2));
  expect(world.changes.length).toBeGreaterThan(0);
});

Then('I see the same change', async ({ page, world }) => {
  await expect(page.getByRole('article').first().getByRole('listitem')).toHaveText(world.changes ?? []);
});
