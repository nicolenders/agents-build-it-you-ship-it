import { expect, type Page } from '@playwright/test';
import { addMonth, openActivity, openKeyFigure } from '../demo.ts';
import { Given, Then, When } from './world.ts';

const thisMonth = async (page: Page) => ((await (await page.request.get('/api/session')).json()) as { thisMonth: string }).thisMonth;
const monthField = (page: Page) => page.getByLabel(/^(Month|Monat)$/);
const valueField = (page: Page) => page.getByLabel(/^(Result in|Ergebnis in)/);
const save = (page: Page) => page.getByRole('button', { name: /^(Save result|Ergebnis speichern)$/ }).click();
const rows = (page: Page) => page.getByRole('table').locator('tbody tr');

async function record(page: Page, text: string) {
  await openKeyFigure(page, 'People trained');
  await expect(monthField(page)).toHaveValue(await thisMonth(page));
  await valueField(page).fill(text);
  await save(page);
}

/** The newest row of the table is this month as soon as a value is there. */
async function expectValue(page: Page, text: string) {
  await expect(rows(page)).toHaveCount(4);
  await expect(rows(page).last().getByRole('cell').first()).toHaveText(text.replace(' ', '\u00A0'));
}

// REQ-005-AC2
When('I open a key figure with the value 72.5', async ({ page }) => {
  await openKeyFigure(page, 'Hours saved');
});

Then('I see {string}', async ({ page }, text: string) => {
  await expect(page.getByRole('main').getByText(text).last()).toBeVisible();
});

// REQ-006-AC1. The demo data already has a key figure with this name, so the new one is the second.
When(
  'I add the key figure {string} with the unit {string}, baseline {int} and target {int} to the activity {string}',
  async ({ page }, name: string, unit: string, baseline: number, target: number, title: string) => {
    await openActivity(page, title);
    await expect(page.getByRole('link', { name, exact: true })).toHaveCount(1);
    await page.getByLabel('Name').fill(name);
    await page.getByLabel('Unit').fill(unit);
    await page.getByLabel('Baseline').fill(String(baseline));
    await page.getByLabel('Target').fill(String(target));
    await page.getByRole('button', { name: 'Add key figure' }).click();
  },
);

Then('the activity shows the key figure {string} with baseline {int} and target {int}', async ({ page }, name: string, baseline: number, target: number) => {
  const entries = page.getByRole('listitem').filter({ hasText: name });
  await expect(entries).toHaveCount(2);
  await expect(entries.last()).toContainText(`Baseline ${baseline}\u00A0%, target ${target}\u00A0%`);
});

// REQ-006-AC2
When('I save a key figure with baseline {int} and target {int}', async ({ page }, baseline: number, target: number) => {
  await openActivity(page, 'Prompt training');
  await page.getByLabel('Name').fill('Not saved');
  await page.getByLabel('Unit').fill('%');
  await page.getByLabel('Baseline').fill(String(baseline));
  await page.getByLabel('Target').fill(String(target));
  await page.getByRole('button', { name: 'Add key figure' }).click();
});

Then('I see a message at the target', async ({ page }) => {
  await expect(page.getByLabel('Target')).toBeFocused();
  await expect(page.getByLabel('Target')).toHaveAccessibleDescription(/must differ from the baseline/);
});

Then('the key figure is not saved', async ({ page }) => {
  await page.reload();
  await expect(page.getByRole('link', { name: 'People trained' })).toBeVisible();
  await expect(page.getByRole('link', { name: 'Not saved' })).toHaveCount(0);
});

// REQ-007-AC1
Given('the key figure {string} has no value for this month', async ({ page }, name: string) => {
  await openKeyFigure(page, name);
  await expect(rows(page)).toHaveCount(3);
});

When('I record {int} for this month', async ({ page }, value: number) => {
  await record(page, String(value));
});

Then('the key figure {string} shows {int} % for this month', async ({ page }, _: string, value: number) => {
  await expectValue(page, `${value} %`);
  // Not only on the screen. No reload here, because the next step looks at the message.
  const figure = (await (await page.request.get(`/api/key-figures/${page.url().split('/').at(-1)}`)).json()) as { values: unknown[] };
  expect(figure.values.at(-1)).toEqual({ month: await thisMonth(page), value, recordedBy: 'Mia Muster' });
});

Then('I see the message {string}', async ({ page }, text: string) => {
  await expect(page.getByRole('status').filter({ hasText: text })).toBeVisible();
});

// REQ-007-AC2
Given('the key figure {string} has the value {int} for this month', async ({ page }, _: string, value: number) => {
  await record(page, String(value));
  await expectValue(page, `${value} %`);
});

Then('I am asked whether {int} should replace {int}', async ({ page }, next: number, old: number) => {
  const question = page.getByText(`already has the value ${old}\u00A0%. Replace it with ${next}\u00A0%?`);
  await expect(question).toBeFocused();
});

When('I confirm', async ({ page }) => {
  await page.getByRole('button', { name: 'Replace' }).click();
  await expect(page.getByRole('status').filter({ hasText: 'Result saved' })).toBeVisible();
});

When('I record {int} for this month and do not confirm', async ({ page }, value: number) => {
  await record(page, String(value));
  await page.getByRole('button', { name: 'Keep 72\u00A0%' }).click();
  await expect(valueField(page)).toBeFocused();
});

// REQ-007-AC3
When('I save the form without a value', async ({ page }) => {
  await openKeyFigure(page, 'People trained');
  await save(page);
});

When('I record {int} for the next month', async ({ page }, value: number) => {
  await openKeyFigure(page, 'People trained');
  await monthField(page).selectOption(addMonth(await thisMonth(page)));
  await valueField(page).fill(String(value));
  await save(page);
});

Then(/^I see the message "(.+)" at the (value|month)$/, async ({ page }, text: string, field: string) => {
  const control = field === 'value' ? valueField(page) : monthField(page);
  await expect(control).toBeFocused();
  await expect(control).toHaveAttribute('aria-invalid', 'true');
  await expect(control).toHaveAccessibleDescription(new RegExp(text));
});

Then('nothing is saved', async ({ page }) => {
  await page.reload();
  await expect(rows(page)).toHaveCount(3);
});

// REQ-007-AC4
When('I open the key figure {string}', async ({ page }, name: string) => {
  await openKeyFigure(page, name);
});

Then('I see its values', async ({ page }) => {
  await expect(rows(page)).toHaveCount(3);
});

Then('I see no form to record a result', async ({ page }) => {
  await expect(page.getByRole('heading', { name: 'Record a result' })).toHaveCount(0);
  await expect(page.getByRole('main').locator('form, input, select, button')).toHaveCount(0);
});

// REQ-007-AC5
When('I record {string} for this month', async ({ page }, text: string) => {
  await record(page, text);
});

Then('the key figure {string} shows {string} for this month', async ({ page }, _: string, text: string) => {
  await expectValue(page, text);
  const month = new Intl.DateTimeFormat('de-DE', { month: 'long', year: 'numeric', timeZone: 'UTC' }).format(new Date(`${await thisMonth(page)}-01`));
  await expect(rows(page).last().getByRole('rowheader')).toHaveText(month);
});

// REQ-008-AC1, REQ-008-AC2 and REQ-008-AC3. The values are part of the demo data.
Given(/^the key figure "(.+)" has (?:values for three months|no values)$/, ({ world }, name: string) => {
  world.open = (page) => openKeyFigure(page, name);
});

Then('I see a chart with three bars and the target', async ({ page }) => {
  const chart = page.getByRole('img', { name: 'Bar chart of People trained' });
  await expect(chart.locator('.bar')).toHaveCount(3);
  await expect(chart.locator('.target')).toHaveCount(1);
  await expect(chart).toContainText('Target 80\u00A0%');
});

Then('a table shows the same three values', async ({ page }) => {
  const values = ['31\u00A0%', '44\u00A0%', '58\u00A0%'];
  await expect(rows(page).getByRole('cell', { name: '%' })).toHaveText(values);
  await expect(page.locator('.chart .in-bar')).toHaveText(values);
});
