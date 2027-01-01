import { spawnSync } from 'node:child_process';
import { expect } from '@playwright/test';
import { firstId, openKeyFigure, signInAs, type RoleName } from '../demo.ts';
import { Given, Then, When } from './world.ts';

// Steps that many requirements use, and REQ-001: sign in with a role.

Given('I am not signed in', async ({ page }) => {
  await page.goto('/');
  await expect(page.getByRole('heading', { level: 1, name: 'Sign in' })).toBeVisible();
});

Given(/^I am signed in as a (viewer|contributor|lead)$/, async ({ page }, role: RoleName) => {
  await signInAs(page, role);
});

Given(/^I am signed in as a (viewer|contributor|lead) and use (English|German)$/, async ({ page }, role: RoleName, language: string) => {
  await signInAs(page, role);
  await page.getByRole('button', { name: language === 'German' ? 'Deutsch' : 'English' }).click();
});

// REQ-001-AC1
When('I sign in as {string}', async ({ page }, name: string) => {
  await page.getByRole('button', { name: `Sign in as ${name}` }).click();
});

Then('I see that I am signed in as {string} with the role {string}', async ({ page }, name: string, role: string) => {
  await expect(page.getByRole('banner')).toContainText(`${name}, ${role}`);
});

// REQ-001-AC2
When('I open the page "Activities"', async ({ page }) => {
  await page.goto('/');
});

Then('I see the sign-in page', async ({ page }) => {
  await expect(page.getByRole('heading', { level: 1, name: 'Sign in' })).toBeVisible();
  await expect(page.getByText('Prompt training')).toHaveCount(0);
});

// REQ-001-AC3, REQ-006-AC3 and REQ-007-AC4: the API refuses, not only the user interface.
When('I try to change an activity through the API', async ({ page, world }) => {
  const id = await firstId(page, '/api/activities', 'Prompt training');
  const activity = (await (await page.request.get(`/api/activities/${id}`)).json()) as { accountable: { id: string } };
  world.answer = await page.request.put(`/api/activities/${id}`, {
    data: { ...activity, title: 'Changed', accountableId: activity.accountable.id, contributorIds: [] },
  });
});

When('I try to add a key figure through the API', async ({ page, world }) => {
  const id = await firstId(page, '/api/activities', 'Prompt training');
  world.answer = await page.request.post(`/api/activities/${id}/key-figures`, { data: { name: 'New', unit: '%', baseline: 0, target: 1 } });
});

When('I try to record a value through the API', async ({ page, world }) => {
  await openKeyFigure(page, 'People trained');
  const id = page.url().split('/').at(-1) ?? '';
  const { thisMonth } = (await (await page.request.get('/api/session')).json()) as { thisMonth: string };
  world.answer = await page.request.put(`/api/key-figures/${id}/values/${thisMonth}`, { data: { value: 72, replaces: null } });
});

Then('the API answers that I am not allowed to do this', async ({ world }) => {
  expect(world.answer?.status()).toBe(403);
  expect(await world.answer?.json()).toEqual({ errors: [{ field: '', code: 'access.forbidden' }] });
});

// REQ-001-AC4: starts the real image a second time, with the settings of a production environment.
Given('the demo sign-in is switched on', () => {
  // This is the setting that the next step passes on.
});

When('the application starts in production', ({ world }) => {
  const image = process.env.APP_IMAGE ?? 'tracker-app';
  const settings = ['--env', 'ASPNETCORE_ENVIRONMENT=Production', '--env', 'DemoSignIn__Enabled=true'];
  const run = spawnSync('docker', ['run', '--rm', ...settings, image], { encoding: 'utf8', timeout: 25_000 });
  world.start = { code: run.status, output: run.stdout + run.stderr };
});

Then('the start fails with a message that names the demo sign-in', ({ world }) => {
  expect(world.start?.code).not.toBe(0);
  expect(world.start?.output).toContain('The demo sign-in must not run');
});

