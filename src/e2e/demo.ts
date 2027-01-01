import { expect, type Page } from '@playwright/test';

/** One invented person for each role, see src/api/Tracker.Api/Data/DemoData.cs. */
export const PERSON = { viewer: 'Vera Vorlage', contributor: 'Tom Beispiel', lead: 'Mia Muster' } as const;
export type RoleName = keyof typeof PERSON;

export async function resetDemo(page: Page) {
  const response = await page.request.post('/api/demo/reset', { headers: { 'X-Demo-Reset': 'yes' } });
  expect(response.ok()).toBe(true);
}

/** Signs in without the sign-in page, which has its own scenario. */
export async function signInAs(page: Page, role: RoleName) {
  const people = (await (await page.request.get('/api/demo/people')).json()) as { id: string; name: string }[];
  const personId = people.find((p) => p.name === PERSON[role])?.id;
  const response = await page.request.post('/api/demo/session', { data: { personId } });
  expect(response.ok()).toBe(true);
  await page.goto('/');
  await expect(page.getByRole('heading', { level: 1 })).toBeVisible();
}

export async function openActivity(page: Page, title: string) {
  await page.goto('/');
  await page.getByRole('link', { name: title, exact: true }).click();
  await expect(page.getByRole('heading', { level: 1, name: title })).toBeVisible();
}

/** The activity that a key figure of the demo data belongs to. */
const ACTIVITY_OF: Record<string, string> = { 'People trained': 'Prompt training', 'Ideas tested': 'Idea workshop', 'Hours saved': 'Meeting summaries pilot' };

export async function openKeyFigure(page: Page, name: string) {
  await openActivity(page, ACTIVITY_OF[name] ?? '');
  await page.getByRole('link', { name, exact: true }).click();
  await expect(page.getByRole('heading', { level: 1, name })).toBeVisible();
}

/** The month after one such as 2026-12. */
export function addMonth(month: string) {
  const date = new Date(`${month}-01`);
  date.setUTCMonth(date.getUTCMonth() + 1);
  return date.toISOString().slice(0, 7);
}

export async function firstId(page: Page, path: string, name: string) {
  const list = (await (await page.request.get(path)).json()) as { id: string; title?: string; name?: string }[];
  const id = list.find((entry) => (entry.title ?? entry.name) === name)?.id;
  expect(id, `${name} is not in ${path}`).toBeDefined();
  return id as string;
}
