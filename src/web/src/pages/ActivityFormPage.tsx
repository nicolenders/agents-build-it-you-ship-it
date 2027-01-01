import { useCallback, useState } from 'react';
import { Link, useNavigate, useParams } from 'react-router';
import { api, send, STATES, STREAMS, type Activity, type ActivityInput, type Person } from '../api/client';
import { useSession } from '../api/session';
import { useData } from '../api/useData';
import { Field, FormProblems, useSubmit } from '../components/Form';
import { Loaded, PageTitle } from '../components/Page';
import { useI18n } from '../i18n/i18n';

/** REQ-002 and REQ-004: create or change an activity. */
export function ActivityFormPage() {
  const { id } = useParams();
  const loaded = useData(
    useCallback(async () => {
      const [people, activity] = await Promise.all([
        send(api.GET('/api/people')),
        id === undefined ? undefined : send(api.GET('/api/activities/{id}', { params: { path: { id } } })),
      ]);
      return { people, activity };
    }, [id]),
  );
  return <Loaded from={loaded}>{({ people, activity }) => <ActivityForm key={id} people={people} activity={activity} />}</Loaded>;
}

function ActivityForm({ people, activity }: { people: Person[]; activity?: Activity }) {
  const { t } = useI18n();
  const navigate = useNavigate();
  const { today } = useSession().session;
  const [input, setInput] = useState({
    title: activity?.title ?? '',
    description: activity?.description ?? '',
    stream: activity?.stream ?? STREAMS[0],
    state: activity?.state ?? STATES[0],
    startsOn: activity?.startsOn ?? today,
    endsOn: activity?.endsOn ?? '',
    progress: String(activity?.progress ?? 0),
    accountableId: activity?.accountable.id ?? '',
    contributorIds: activity?.contributors.map((p) => p.id) ?? [],
    links: activity?.links.join('\n') ?? '',
  });
  const change = (part: Partial<typeof input>) => {
    setInput({ ...input, ...part });
  };
  const back = activity ? `/activities/${activity.id}` : '/';

  const { problems, formProps } = useSubmit(async () => {
    const body: ActivityInput = {
      ...input,
      startsOn: input.startsOn || null,
      endsOn: input.endsOn || null,
      progress: /^\d{1,3}$/.test(input.progress.trim()) ? Number(input.progress) : null,
      accountableId: input.accountableId || null,
      links: input.links.split('\n').map((line) => line.trim()).filter(Boolean),
      version: activity?.version ?? 0,
    };
    await (activity
      ? send(api.PUT('/api/activities/{id}', { params: { path: { id: activity.id } }, body }))
      : send(api.POST('/api/activities', { body })));
    await navigate(back);
  });

  return (
    <>
      <PageTitle>{activity ? t('activity.editTitle', { title: activity.title }) : t('activities.new')}</PageTitle>
      <form {...formProps} className="card narrow">
        <Field label={t('activity.title')} name="title" problems={problems}>
          {(props) => <input {...props} value={input.title} onChange={(e) => { change({ title: e.target.value }); }} />}
        </Field>
        <Field label={t('activity.description')} name="description" problems={problems}>
          {(props) => <textarea {...props} rows={3} value={input.description} onChange={(e) => { change({ description: e.target.value }); }} />}
        </Field>
        <div className="side-by-side">
          <Field label={t('activity.stream')} name="stream" problems={problems}>
            {(props) => (
              <select {...props} value={input.stream} onChange={(e) => { change({ stream: STREAMS.find((s) => s === e.target.value) ?? input.stream }); }}>
                {STREAMS.map((s) => <option key={s} value={s}>{t(`stream.${s}`)}</option>)}
              </select>
            )}
          </Field>
          <Field label={t('activity.state')} name="state" problems={problems}>
            {(props) => (
              <select {...props} value={input.state} onChange={(e) => { change({ state: STATES.find((s) => s === e.target.value) ?? input.state }); }}>
                {STATES.map((s) => <option key={s} value={s}>{t(`state.${s}`)}</option>)}
              </select>
            )}
          </Field>
          <Field label={t('activity.progressInput')} name="progress" problems={problems}>
            {(props) => <input {...props} inputMode="numeric" value={input.progress} onChange={(e) => { change({ progress: e.target.value }); }} />}
          </Field>
        </div>
        <div className="side-by-side">
          <Field label={t('activity.startsOn')} name="startsOn" problems={problems}>
            {(props) => <input {...props} type="date" value={input.startsOn} onChange={(e) => { change({ startsOn: e.target.value }); }} />}
          </Field>
          <Field label={t('activity.endsOn')} name="endsOn" problems={problems}>
            {(props) => <input {...props} type="date" value={input.endsOn} onChange={(e) => { change({ endsOn: e.target.value }); }} />}
          </Field>
        </div>
        <Field label={t('activity.accountable')} name="accountableId" problems={problems}>
          {(props) => (
            <select {...props} value={input.accountableId} onChange={(e) => { change({ accountableId: e.target.value }); }}>
              <option value="">{t('activity.choosePerson')}</option>
              {people.map((p) => <option key={p.id} value={p.id}>{p.name}</option>)}
            </select>
          )}
        </Field>
        <fieldset>
          <legend>{t('activity.contributors')}</legend>
          {people.filter((p) => p.id !== input.accountableId).map((p) => (
            <label key={p.id}>
              <input
                type="checkbox"
                checked={input.contributorIds.includes(p.id)}
                onChange={(e) => {
                  const others = input.contributorIds.filter((other) => other !== p.id);
                  change({ contributorIds: e.target.checked ? [...others, p.id] : others });
                }}
              /> {p.name}
            </label>
          ))}
        </fieldset>
        <Field label={t('activity.links')} name="links" problems={problems} hint={t('activity.linksHint')}>
          {(props) => <textarea {...props} rows={2} value={input.links} onChange={(e) => { change({ links: e.target.value }); }} />}
        </Field>
        <FormProblems problems={problems} />
        <div className="buttons">
          <button>{t('activity.save')}</button>
          <Link className="button secondary" to={back}>{t('activity.cancel')}</Link>
        </div>
      </form>
    </>
  );
}
