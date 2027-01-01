import { createContext, use, useEffect, useMemo, useState, type ReactNode } from 'react';
import de from '../locales/de.json';
import en from '../locales/en.json';
import { formatDate, formatMonth, formatValue, type Language } from './format';

export type TextKey = keyof typeof en;

const TEXTS: Record<Language, Record<TextKey, string>> = { en, de };
const STORAGE_KEY = 'language';

export function translate(language: Language, key: TextKey, values: Record<string, string | number> = {}): string {
  return TEXTS[language][key].replace(/\{(\w+)\}/g, (_, name: string) => String(values[name]));
}

/** The text for a code of the API. A code that the frontend does not know gets a general message (ADR-002). */
export function errorKey(code: string): TextKey {
  const key = `error.${code}`;
  return key in en ? (key as TextKey) : 'error.request.failed';
}

function createI18n(language: Language, setLanguage: (language: Language) => void) {
  return {
    language,
    setLanguage,
    t: (key: TextKey, values?: Record<string, string | number>) => translate(language, key, values),
    date: (isoDate: string) => formatDate(language, isoDate),
    month: (month: string, style?: 'long' | 'short') => formatMonth(language, month, style),
    value: (value: number, unit: string) => formatValue(language, value, unit),
  };
}

const I18nContext = createContext<ReturnType<typeof createI18n> | null>(null);

function firstLanguage(): Language {
  const saved = localStorage.getItem(STORAGE_KEY) ?? navigator.language;
  return saved.startsWith('de') ? 'de' : 'en';
}

export function I18nProvider({ children }: { children: ReactNode }) {
  const [language, setLanguage] = useState(firstLanguage);
  useEffect(() => {
    document.documentElement.lang = language;
    localStorage.setItem(STORAGE_KEY, language);
  }, [language]);
  const value = useMemo(() => createI18n(language, setLanguage), [language]);
  return <I18nContext value={value}>{children}</I18nContext>;
}

export function useI18n() {
  const value = use(I18nContext);
  if (!value) throw new Error('useI18n needs an I18nProvider');
  return value;
}
