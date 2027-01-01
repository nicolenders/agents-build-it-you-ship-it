import type { APIResponse, Page } from '@playwright/test';
import { createBdd, test as base } from 'playwright-bdd';
import { resetDemo, signInAs } from '../demo.ts';

/** What a scenario remembers from one step to the next. */
type World = { answer?: APIResponse; start?: { code: number | null; output: string }; before?: number; changes?: string[]; open?: (page: Page) => Promise<void> };

export const test = base.extend<{ world: World; freshData: undefined }>({
  world: async ({}, use) => use({}),
  // Every scenario starts with the same invented data.
  freshData: [async ({ page }, use) => { await resetDemo(page); await use(undefined); }, { auto: true }],
});

export const { Given, When, Then } = createBdd(test);

/** "It" is the entry that the scenario has named before. */
When(/^I open (?:it|its activity) as a viewer$/, async ({ page, world }) => {
  await signInAs(page, 'viewer');
  await world.open?.(page);
});
