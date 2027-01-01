import { api, send } from '../api/client';
import { useData } from '../api/useData';
import { FormProblems, useSubmit } from '../components/Form';
import { Loaded, PageTitle } from '../components/Page';
import { useI18n } from '../i18n/i18n';

const loadPeople = () => send(api.GET('/api/demo/people'));

/** REQ-001: the demo sign-in. Without it, the API does not know this address and the page says so. */
export function SignInPage({ onSignedIn }: { onSignedIn: () => void }) {
  const { t } = useI18n();
  const people = useData(loadPeople);
  if (people.error?.status === 404) {
    return <><PageTitle>{t('signIn.title')}</PageTitle><p>{t('signIn.unavailable')}</p></>;
  }
  return (
    <>
      <PageTitle>{t('signIn.title')}</PageTitle>
      <p>{t('signIn.explain')}</p>
      <Loaded from={people}>
        {(list) => (
          <ul className="people">
            {list.map((person) => (
              <li className="card" key={person.id}>
                <h2>{person.name}</h2>
                <p><strong>{t(`role.${person.role}`)}</strong><br />{t(`role.${person.role}.may`)}</p>
                <SignInButton personId={person.id} name={person.name} onSignedIn={onSignedIn} />
              </li>
            ))}
          </ul>
        )}
      </Loaded>
    </>
  );
}

function SignInButton({ personId, name, onSignedIn }: { personId: string; name: string; onSignedIn: () => void }) {
  const { t } = useI18n();
  const { problems, formProps } = useSubmit(async () => {
    await send(api.POST('/api/demo/session', { body: { personId } }));
    onSignedIn();
  });
  return (
    <form {...formProps}>
      <button>{t('signIn.as', { name })}</button>
      <FormProblems problems={problems} />
    </form>
  );
}
