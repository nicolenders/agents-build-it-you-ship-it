import { useState } from 'react';
import { parseNumber, rewriteNumber } from '../i18n/format';
import { useI18n } from '../i18n/i18n';

/** The text of a number field. A typed number is written again when the language changes. */
export function useNumberText() {
  const { language } = useI18n();
  const [typed, setTyped] = useState({ text: '', language });
  const text = typed.language === language ? typed.text : rewriteNumber(typed.language, language, typed.text);
  return {
    number: parseNumber(language, text),
    clear: () => {
      setTyped({ text: '', language });
    },
    inputProps: {
      inputMode: 'decimal' as const,
      autoComplete: 'off',
      value: text,
      onChange: (event: { target: { value: string } }) => {
        setTyped({ text: event.target.value, language });
      },
    },
  };
}
