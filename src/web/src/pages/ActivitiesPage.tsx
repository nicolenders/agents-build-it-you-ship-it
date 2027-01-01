import { useCallback } from 'react';
import { Link, useSearchParams } from 'react-router';
import { api, send, STATES, STREAMS } from '../api/client';
import { useSession } from '../api/session';
import { useData } from '../api/useData';
import { Loaded, PageTitle, Progress, StateLabel } from '../components/Page';
import { useI18n } from '../i18n/i18n';

const loadPeople = () => send(api.GET('/api/people'));

/** REQ-009. The filters are part of the address, so a filtered overview can be shared as a link. */
export function ActivitiesPage() {
  const { t } = useI18n();
  const { canEdit } = useSession();
  const [search, setSearch] = useSearchParams();
  const stream = STREAMS.find((s) => s === search.get('stream'));
  const state = STATES.find((s) => s === search.get('state'));
  const personId = search.get('person') ?? undefined;
  const people = useData(loadPeople);
  const activities = useData(
    useCallback(() => send(api.GET('/api/activities', { params: { query: { stream, state, personId } } })), [stream, state, personId]),
  );
  const filter = (name: string) => (event: { target: { value: string } }) => {
    const next = new URLSearchParams(search);
    if (event.target.value) next.set(name, event.target.value);
    else next.delete(name);
    setSearch(next, { replace: true });
  };
  const clear = () => {
    setSearch({}, { replace: true });
  };

  return (
    <>
      <div className="title-row">
        <PageTitle>{t('activities.title')}</PageTitle>
        {canEdit && <Link className="button" to="/activities/new">{t('activities.new')}</Link>}
      </div>
      <form className="filters" role="search" aria-label={t('activities.filters')}>
        <label>{t('activity.stream')}
          <select value={stream ?? ''} onChange={filter('stream')}>
            <option value="">{t('activities.all')}</option>
            {STREAMS.map((s) => <option key={s} value={s}>{t(`stream.${s}`)}</option>)}
          </select>
        </label>
        <label>{t('activity.state')}
          <select value={state ?? ''} onChange={filter('state')}>
            <option value="">{t('activities.all')}</option>
            {STATES.map((s) => <option key={s} value={s}>{t(`state.${s}`)}</option>)}
          </select>
        </label>
        <label>{t('activity.accountable')}
          <select value={personId ?? ''} onChange={filter('person')}>
            <option value="">{t('activities.all')}</option>
            {people.data?.map((p) => <option key={p.id} value={p.id}>{p.name}</option>)}
          </select>
        </label>
        {search.size > 0 && <button type="button" className="secondary" onClick={clear}>{t('activities.clear')}</button>}
      </form>
      <Loaded from={activities}>
        {(list) => (
          <>
            <p role="status">{list.length === 0 ? t('activities.none') : t(list.length === 1 ? 'activities.count.one' : 'activities.count.other', { count: list.length })}</p>
            <ul className="activities">
              {list.map((a) => (
                <li key={a.id}>
                  <h2><Link to={`/activities/${a.id}`}>{a.title}</Link></h2>
                  <dl>
                    <div><dt>{t('activity.stream')}</dt><dd>{t(`stream.${a.stream}`)}</dd></div>
                    <div><dt>{t('activity.state')}</dt><dd><StateLabel state={a.state} /></dd></div>
                    <div><dt>{t('activity.progress')}</dt><dd><Progress value={a.progress} /></dd></div>
                    <div><dt>{t('activity.accountable')}</dt><dd>{a.accountable.name}</dd></div>
                  </dl>
                </li>
              ))}
            </ul>
          </>
        )}
      </Loaded>
    </>
  );
}
