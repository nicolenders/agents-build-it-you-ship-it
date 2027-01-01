import { useCallback, useMemo } from 'react';
import { Link, Route, Routes } from 'react-router';
import { api, send } from './api/client';
import { SessionContext } from './api/session';
import { useData } from './api/useData';
import { Layout } from './components/Layout';
import { Loaded, PageTitle } from './components/Page';
import { useI18n } from './i18n/i18n';
import { ActivitiesPage } from './pages/ActivitiesPage';
import { ActivityFormPage } from './pages/ActivityFormPage';
import { ActivityPage } from './pages/ActivityPage';
import { KeyFigurePage } from './pages/KeyFigurePage';
import { SignInPage } from './pages/SignInPage';
import { WhatsNewPage } from './pages/WhatsNewPage';

const loadSession = () => send(api.GET('/api/session'));

function NotFoundPage() {
  const { t } = useI18n();
  return (
    <>
      <PageTitle>{t('notFound.title')}</PageTitle>
      <p><Link to="/">{t('notFound.back')}</Link></p>
    </>
  );
}

export function App() {
  const loaded = useData(loadSession);
  const { data: session, error, reload } = loaded;
  const signOut = useCallback(() => {
    void send(api.DELETE('/api/session')).finally(reload);
  }, [reload]);
  const state = useMemo(() => (session ? { session, signOut } : null), [session, signOut]);

  if (error?.status === 401) return <Layout signedIn={false}><SignInPage onSignedIn={reload} /></Layout>;
  if (!state) return <Layout signedIn={false}><Loaded from={loaded}>{() => null}</Loaded></Layout>;
  return (
    <SessionContext value={state}>
      <Layout signedIn>
        <Routes>
          <Route path="/" element={<ActivitiesPage />} />
          <Route path="/activities/new" element={<ActivityFormPage />} />
          <Route path="/activities/:id" element={<ActivityPage />} />
          <Route path="/activities/:id/edit" element={<ActivityFormPage />} />
          <Route path="/key-figures/:id" element={<KeyFigurePage />} />
          <Route path="/whats-new" element={<WhatsNewPage />} />
          <Route path="*" element={<NotFoundPage />} />
        </Routes>
      </Layout>
    </SessionContext>
  );
}
