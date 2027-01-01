import { expect, type Page } from '@playwright/test';
import { openActivity } from '../demo.ts';
import { Given, Then, When } from './world.ts';

const invalid = (page: Page, label: string) => page.getByLabel(label, { exact: true }).and(page.locator('[aria-invalid="true"]'));

/** The message belongs to the field, so that screen readers read both. */
async function expectMessageAt(page: Page, label: string, message: string) {
  await expect(invalid(page, label)).toBeFocused();
  await expect(invalid(page, label)).toHaveAccessibleDescription(new RegExp(message));
}

const fact = (page: Page, name: string) => page.locator('.facts > div', { has: page.getByText(name, { exact: true }) }).locator('dd');
const card = (page: Page, name: string) => page.getByRole('region', { name, exact: true });
const save = (page: Page) => page.getByRole('button', { name: 'Save activity' }).click();

async function edit(page: Page, title: string) {
  await openActivity(page, title);
  await page.getByRole('link', { name: 'Edit activity' }).click();
  await expect(page.getByRole('heading', { level: 1, name: `Edit ${title}` })).toBeVisible();
}

// REQ-002-AC1
When('I create the activity {string}', async ({ page }, title: string) => {
  await page.getByRole('link', { name: 'New activity' }).click();
  await page.getByLabel('Title').fill(title);
  await page.getByLabel('End', { exact: true }).fill('2099-12-31');
  await page.getByLabel('Accountable person').selectOption('Tom Beispiel');
  await save(page);
});

Then('the list shows the activity {string}', async ({ page }, title: string) => {
  await expect(page.getByRole('main').getByRole('link', { name: title })).toBeVisible();
});

// REQ-002-AC2
When('I set the progress of the activity {string} to {int} percent', async ({ page }, title: string, progress: number) => {
  await edit(page, title);
  await page.getByLabel('Progress in %').fill(String(progress));
  await save(page);
});

Then('the activity {string} shows a progress of {int} percent', async ({ page }, title: string, progress: number) => {
  await expect(page.getByRole('heading', { level: 1, name: title, exact: true })).toBeVisible();
  await expect(fact(page, 'Progress')).toContainText(`${progress}\u00A0%`);
});

// REQ-002-AC3
When('I save an activity that ends before it starts', async ({ page }) => {
  await edit(page, 'Prompt training');
  await page.getByLabel('Title').fill('Not saved');
  await page.getByLabel('End', { exact: true }).fill('2001-01-01');
  await save(page);
});

Then('I see a message at the end date', async ({ page }) => {
  await expectMessageAt(page, 'End', 'The end must not be before the start');
});

Then('the activity is not saved', async ({ page }) => {
  await page.goto('/');
  await expect(page.getByRole('link', { name: 'Prompt training' })).toBeVisible();
  await expect(page.getByText('Not saved')).toHaveCount(0);
});

// REQ-002-AC4
When('I open the activity {string}', async ({ page }, title: string) => {
  await openActivity(page, title);
});

Then('I see its description', async ({ page }) => {
  await expect(page.getByText('Two hours for every team')).toBeVisible();
});

Then('I see no button to change it', async ({ page }) => {
  await expect(page.getByRole('link', { name: 'Edit activity' })).toHaveCount(0);
  await expect(page.getByRole('main').getByRole('button')).toHaveCount(0);
});

// REQ-003-AC1
When('I add the milestone {string} to the activity {string}', async ({ page }, milestone: string, title: string) => {
  await openActivity(page, title);
  await page.getByLabel('Milestone', { exact: true }).fill(milestone);
  await page.getByLabel('Due date').fill('2099-03-04');
  await page.getByRole('button', { name: 'Add milestone' }).click();
});

Then('the activity shows the milestone {string} with its due date', async ({ page }, milestone: string) => {
  await expect(page.getByRole('listitem').filter({ hasText: milestone })).toContainText('Due 4 Mar 2099');
});

// REQ-003-AC2
When('I mark the milestone {string} as reached', async ({ page }, milestone: string) => {
  await openActivity(page, 'Prompt training');
  await page.getByRole('button', { name: `Mark as reached: ${milestone}` }).click();
});

Then('the milestone {string} shows the date of today', async ({ page }, milestone: string) => {
  const { today } = (await (await page.request.get('/api/session')).json()) as { today: string };
  const text = new Intl.DateTimeFormat('en-GB', { dateStyle: 'medium', timeZone: 'UTC' }).format(new Date(today));
  await expect(page.getByRole('listitem').filter({ hasText: milestone })).toContainText(`Reached ${text}`);
});

// REQ-003-AC3
Given('the milestone {string} was due last week and is not reached', ({ world }) => {
  // Part of the demo data.
  world.open = (page) => openActivity(page, 'Meeting summaries pilot');
});

Then('the milestone {string} is marked with the word {string}', async ({ page }, milestone: string, word: string) => {
  await expect(page.getByRole('listitem').filter({ hasText: milestone })).toContainText(word);
});

// REQ-004-AC1
Then('I see one accountable person', async ({ page }) => {
  await expect(fact(page, 'Accountable person')).toHaveText('Mia Muster');
});

Then('I see the contributors', async ({ page }) => {
  await expect(fact(page, 'Contributors')).toHaveText('Lars Entwurf, Tom Beispiel');
});

// REQ-004-AC2
When('I make {string} accountable for the activity {string}', async ({ page }, person: string, title: string) => {
  await edit(page, title);
  await page.getByLabel('Accountable person').selectOption(person);
  await save(page);
});

Then('the activity {string} shows {string} as the accountable person', async ({ page }, title: string, person: string) => {
  await expect(page.getByRole('heading', { level: 1, name: title, exact: true })).toBeVisible();
  await expect(fact(page, 'Accountable person')).toHaveText(person);
});

// REQ-004-AC3
When('I save an activity without an accountable person', async ({ page }) => {
  await edit(page, 'Prompt training');
  await page.getByLabel('Title').fill('Not saved');
  await page.getByLabel('Accountable person').selectOption('Please choose');
  await save(page);
});

Then('I see a message at the accountable person', async ({ page }) => {
  await expectMessageAt(page, 'Accountable person', 'Choose a person');
});

// REQ-009-AC1
When('I open the overview', async ({ page }) => {
  await page.goto('/');
});

Then('every activity shows its stream, state, progress and accountable person', async ({ page }) => {
  const rows = page.locator('ul.activities > li');
  await expect(rows).toHaveCount(6);
  for (const row of await rows.all()) {
    await expect(row.locator('dt')).toHaveText(['Stream', 'State', 'Progress', 'Accountable person']);
    await expect(row.locator('dd')).toHaveText([/\w/, /\w/, /\d+\s%/, /\w+ \w+/]);
  }
});

// REQ-009-AC2
When('I filter by the stream {string} and the state {string}', async ({ page }, stream: string, state: string) => {
  await page.getByLabel('Stream').selectOption(stream);
  await page.getByLabel('State').selectOption(state);
});

Then('I see only active activities of the stream {string}', async ({ page }, stream: string) => {
  const rows = page.locator('ul.activities > li');
  await expect(rows).toHaveCount(1);
  await expect(rows).toContainText(stream);
  await expect(rows).toContainText('Active');
});

// REQ-009-AC3
When('I choose filters that match no activity', async ({ page }) => {
  await page.getByLabel('Stream').selectOption('Governance');
  await page.getByLabel('State').selectOption('Planned');
});

When('I remove the filters', async ({ page }) => {
  await page.getByRole('button', { name: 'Remove filters' }).click();
});

Then('I see all activities', async ({ page }) => {
  await expect(page.locator('ul.activities > li')).toHaveCount(6);
});

// REQ-010-AC1
When('I add the result {string} to the activity {string}', async ({ page }, text: string, title: string) => {
  await openActivity(page, title);
  await page.getByLabel('What has it brought?').fill(text);
  await page.getByRole('button', { name: 'Add result' }).click();
});

Then('the activity shows the result {string}', async ({ page }, text: string) => {
  await expect(card(page, 'Results').getByRole('listitem').first()).toContainText(text);
});

// REQ-010-AC2
Given('the activity {string} has two results with different dates', ({ world }, title: string) => {
  // Part of the demo data.
  world.open = (page) => openActivity(page, title);
});

Then('the newer result is shown first', async ({ page }) => {
  await expect(card(page, 'Results').getByRole('listitem')).toHaveText([/second session/, /best prompts/]);
});

// REQ-010-AC3
When('I save a result without a text', async ({ page, world }) => {
  await openActivity(page, 'Prompt training');
  world.before = await card(page, 'Results').getByRole('listitem').count();
  await page.getByRole('button', { name: 'Add result' }).click();
});

Then('I see a message at the text', async ({ page }) => {
  await expectMessageAt(page, 'What has it brought?', 'Enter a text');
});

Then('the result is not saved', async ({ page, world }) => {
  await page.reload();
  await expect(card(page, 'Results').getByRole('listitem')).toHaveCount(world.before ?? -1);
});

// REQ-005-AC1
When('I switch the language to German', async ({ page }) => {
  await page.evaluate(() => { document.body.dataset.sameDocument = 'yes'; });
  await page.getByRole('button', { name: 'Deutsch' }).click();
});

Then('the navigation shows {string}', async ({ page }, text: string) => {
  await expect(page.getByRole('navigation')).toContainText(text);
  await expect(page.locator('html')).toHaveAttribute('lang', 'de');
});

Then('the page was not loaded again', async ({ page }) => {
  await expect(page.locator('body')).toHaveAttribute('data-same-document', 'yes');
});

// REQ-005-AC3
Then('the activity {string} still has the title {string}', async ({ page }, _: string, title: string) => {
  await expect(page.getByRole('heading', { level: 1, name: 'Aktivitäten' })).toBeVisible();
  await expect(page.getByRole('link', { name: title })).toBeVisible();
});
