export type Language = 'en' | 'de';

// "en-GB", so that nobody has to guess whether 03/04 is in March or in April.
const LOCALES: Record<Language, string> = { en: 'en-GB', de: 'de-DE' };

const asDate = (isoDate: string) => new Date(`${isoDate}T00:00:00Z`);

export const formatNumber = (language: Language, value: number) =>
  new Intl.NumberFormat(LOCALES[language], { maximumFractionDigits: 4 }).format(value);

/** The space does not break, so that number and unit stay together. */
export const formatValue = (language: Language, value: number, unit: string) => `${formatNumber(language, value)}\u00A0${unit}`;

export const formatDate = (language: Language, isoDate: string) =>
  new Intl.DateTimeFormat(LOCALES[language], { dateStyle: 'medium', timeZone: 'UTC' }).format(asDate(isoDate));

/** @param month such as 2027-01 */
export const formatMonth = (language: Language, month: string, style: 'long' | 'short' = 'long') =>
  new Intl.DateTimeFormat(LOCALES[language], { month: style, year: 'numeric', timeZone: 'UTC' }).format(asDate(`${month}-01`));

/** The month that is a number of months after (or before) another one. */
export function addMonths(month: string, count: number): string {
  const date = asDate(`${month}-01`);
  date.setUTCMonth(date.getUTCMonth() + count);
  return date.toISOString().slice(0, 7);
}

/**
 * Reads a number the way the language writes it. Anything unclear is null: "1,234" is not a number in
 * English here, because the same text means 1.234 in German and a wrong guess would be saved unnoticed.
 */
export function parseNumber(language: Language, text: string): number | null {
  const pattern = language === 'de' ? /^-?\d+(,\d+)?$/ : /^-?\d+(\.\d+)?$/;
  const clean = text.trim();
  return pattern.test(clean) ? Number(clean.replace(',', '.')) : null;
}

/** Writes a typed number in the other language. A text that is not a number stays as it is. */
export function rewriteNumber(from: Language, to: Language, text: string): string {
  const value = parseNumber(from, text);
  return value === null ? text : String(value).replace('.', to === 'de' ? ',' : '.');
}
