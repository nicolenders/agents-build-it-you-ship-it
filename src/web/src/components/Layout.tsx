import type { ReactNode } from 'react';
import { NavLink } from 'react-router';
import { useSession } from '../api/session';
import { useI18n } from '../i18n/i18n';

const LANGUAGES = [['en', 'English'], ['de', 'Deutsch']] as const;

function SignedIn() {
  const { t } = useI18n();
  const { session, signOut } = useSession();
  return (
    <>
      <nav aria-label={t('nav.label')}>
        <NavLink to="/">{t('nav.activities')}</NavLink>
        <NavLink to="/whats-new">{t('whatsNew.title')}</NavLink>
      </nav>
      <span>{t('app.signedInAs', { name: session.name, role: t(`role.${session.role}`) })}</span>
      <button type="button" className="plain" onClick={signOut}>{t('app.signOut')}</button>
    </>
  );
}

export function Layout({ signedIn, children }: { signedIn: boolean; children: ReactNode }) {
  const { t, language, setLanguage } = useI18n();
  return (
    <>
      <a className="skip" href="#content">{t('app.skip')}</a>
      <header>
        <span className="logo" aria-hidden="true" />
        <strong>{t('app.name')}</strong>
        {signedIn && <SignedIn />}
        <div className="languages" role="group" aria-label={t('app.language')}>
          {LANGUAGES.map(([code, name]) => (
            <button key={code} type="button" className="plain" lang={code} aria-pressed={code === language} onClick={() => { setLanguage(code); }}>{name}</button>
          ))}
        </div>
      </header>
      <main id="content" tabIndex={-1}>{children}</main>
      <footer>{t('app.demoNote')}</footer>
    </>
  );
}
