import { addMonths, formatDate, formatMonth, formatValue, parseNumber, rewriteNumber } from './format';

describe('REQ-005-AC2 dates and numbers follow the language', () => {
  test('values, dates and months', () => {
    expect(formatValue('en', 72.5, '%')).toBe('72.5\u00A0%');
    expect(formatValue('de', 1072.5, 'h')).toBe('1.072,5\u00A0h');
    expect(formatDate('en', '2027-01-05')).toBe('5 Jan 2027');
    expect(formatDate('de', '2027-01-05')).toBe('05.01.2027');
    expect(formatMonth('de', '2027-03')).toBe('März 2027');
  });
});

describe('REQ-007-AC5 numbers are typed the way the language writes them', () => {
  test.each([
    ['en', '72', 72],
    ['en', ' 72.5 ', 72.5],
    ['en', '-3', -3],
    ['de', '72,5', 72.5],
  ] as const)('%s reads "%s"', (language, text, expected) => {
    expect(parseNumber(language, text)).toBe(expected);
  });

  test.each([
    ['en', ''],
    ['en', 'many'],
    ['en', '72,5'],
    ['en', '1,234'],
    ['de', '72.5'],
    ['de', '1.234'],
    ['en', '1e5'],
  ] as const)('%s does not guess what "%s" means', (language, text) => {
    expect(parseNumber(language, text)).toBeNull();
  });

  test('a typed number changes with the language, other text stays', () => {
    expect(rewriteNumber('en', 'de', '72.5')).toBe('72,5');
    expect(rewriteNumber('de', 'en', '72,5')).toBe('72.5');
    expect(rewriteNumber('en', 'de', 'many')).toBe('many');
  });
});

test('months are counted across the end of a year', () => {
  expect(addMonths('2027-01', -1)).toBe('2026-12');
  expect(addMonths('2026-12', 1)).toBe('2027-01');
});
