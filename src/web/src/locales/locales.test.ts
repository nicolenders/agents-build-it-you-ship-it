import { globSync, readFileSync } from 'node:fs';
import { errorKey } from '../i18n/i18n';
import de from './de.json';
import en from './en.json';

/** Every code that the API can send. In the C# code they look like "value.exists". */
function apiCodes(): Set<string> {
  const files = globSync('../api/Tracker.Api/**/*.cs', { exclude: ['**/obj/**', '**/bin/**'] });
  const codes = files.flatMap((file) => [...readFileSync(file, 'utf8').matchAll(/"([a-z]+\.[a-z][A-Za-z]+)"/g)].map((match) => match[1] ?? ''));
  return new Set(codes.filter((code) => !code.endsWith('.html')));
}

test('every code of the API has a text (ADR-002)', () => {
  const codes = apiCodes();
  expect(codes).toContain('value.exists');
  expect([...codes].filter((code) => !(`error.${code}` in en))).toEqual([]);
});

test('an unknown code gets a general message', () => {
  expect(errorKey('something.new')).toBe('error.request.failed');
});

test('REQ-005-AC1 both languages have the same texts and placeholders', () => {
  const placeholders = (texts: Record<string, string>) =>
    Object.fromEntries(Object.entries(texts).map(([key, text]) => [key, (text.match(/\{\w+\}/g) ?? []).sort()]));
  expect(placeholders(de)).toEqual(placeholders(en));
});
