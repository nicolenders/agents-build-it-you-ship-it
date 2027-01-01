import { useEffect, useRef, type ReactNode } from 'react';
import type { ApiError } from '../api/client';
import { errorKey, useI18n } from '../i18n/i18n';

let opened = false;

/** The heading of a page. It gets the focus, so that screen readers notice the new page. */
export function PageTitle({ children }: { children: string }) {
  const { t } = useI18n();
  const heading = useRef<HTMLHeadingElement>(null);
  useEffect(() => {
    document.title = `${children} – ${t('app.name')}`;
  }, [children, t]);
  useEffect(() => {
    // Not for the first page: there the browser starts at the top on its own.
    if (opened) heading.current?.focus();
    opened = true;
  }, []);
  return <h1 ref={heading} tabIndex={-1}>{children}</h1>;
}

/** Shows that something loads or has failed, and the content as soon as it is there. */
export function Loaded<T>({ from, children }: {
  from: { data?: T; error?: ApiError; reload: () => void };
  children: (data: T) => ReactNode;
}) {
  const { t } = useI18n();
  if (from.error) {
    return (
      <div role="alert">
        <p className="error">{t(errorKey(from.error.problems[0]?.code ?? ''))}</p>
        <button type="button" className="secondary" onClick={from.reload}>{t('app.retry')}</button>
      </div>
    );
  }
  return from.data === undefined ? <p role="status">{t('app.loading')}</p> : children(from.data);
}

const STATE_SYMBOLS = { Planned: '○', Active: '▶', Done: '✓', Stopped: '■' };

export function StateLabel({ state }: { state: keyof typeof STATE_SYMBOLS }) {
  const { t } = useI18n();
  return <span className="state"><span aria-hidden="true">{STATE_SYMBOLS[state]}</span> {t(`state.${state}`)}</span>;
}

export function Progress({ value }: { value: number }) {
  const { t, value: format } = useI18n();
  return (
    <span className="progress">
      <progress value={value} max={100} aria-label={t('activity.progress')} /> {format(value, '%')}
    </span>
  );
}
