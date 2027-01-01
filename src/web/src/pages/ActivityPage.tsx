import { useCallback, useState } from 'react';
import { Link, useParams } from 'react-router';
import { api, send, type Activity } from '../api/client';
import { useSession } from '../api/session';
import { useData } from '../api/useData';
import { Field, FormProblems, useSubmit } from '../components/Form';
import { Loaded, PageTitle, Progress, StateLabel } from '../components/Page';
import { useI18n } from '../i18n/i18n';
import { KeyFigures } from './KeyFigures';

type Part = { activity: Activity; reload: () => void };

export function ActivityPage() {
  const { id = '' } = useParams();
  const activity = useData(useCallback(() => send(api.GET('/api/activities/{id}', { params: { path: { id } } })), [id]));
  return (
    <Loaded from={activity}>
      {(data) => (
        <>
          <Overview activity={data} />
          <div className="columns">
            <Milestones activity={data} reload={activity.reload} />
            <KeyFigures activityId={data.id} />
            <Results activity={data} reload={activity.reload} />
          </div>
        </>
      )}
    </Loaded>
  );
}

function Overview({ activity: a }: { activity: Activity }) {
  const { t, date } = useI18n();
  const { canEdit } = useSession();
  return (
    <>
      <div className="title-row">
        <PageTitle>{a.title}</PageTitle>
        {canEdit && <Link className="button" to={`/activities/${a.id}/edit`}>{t('activity.edit')}</Link>}
      </div>
      <p className="description">{a.description}</p>
      <dl className="facts">
        <div><dt>{t('activity.stream')}</dt><dd>{t(`stream.${a.stream}`)}</dd></div>
        <div><dt>{t('activity.state')}</dt><dd><StateLabel state={a.state} /></dd></div>
        <div><dt>{t('activity.progress')}</dt><dd><Progress value={a.progress} /></dd></div>
        <div><dt>{t('activity.startsOn')}</dt><dd>{date(a.startsOn)}</dd></div>
        <div><dt>{t('activity.endsOn')}</dt><dd>{date(a.endsOn)}</dd></div>
        <div><dt>{t('activity.accountable')}</dt><dd>{a.accountable.name}</dd></div>
        <div><dt>{t('activity.contributors')}</dt><dd>{a.contributors.map((p) => p.name).join(', ') || t('activity.nobody')}</dd></div>
        {a.links.length > 0 && (
          <div><dt>{t('activity.links')}</dt><dd>{a.links.map((link) => <a key={link} href={link} rel="noreferrer">{link}</a>)}</dd></div>
        )}
      </dl>
    </>
  );
}

/** REQ-003 */
function Milestones({ activity, reload }: Part) {
  const { t, date } = useI18n();
  const { canEdit } = useSession();
  return (
    <section className="card" aria-labelledby="milestones">
      <h2 id="milestones">{t('milestones.title')}</h2>
      {activity.milestones.length === 0 && <p>{t('milestones.none')}</p>}
      <ul className="entries">
        {activity.milestones.map((m) => (
          <li key={m.id}>
            <strong>{m.title}</strong>
            <span>{m.reachedOn ? `✓ ${t('milestones.reached', { date: date(m.reachedOn) })}` : t('milestones.due', { date: date(m.dueOn) })}</span>
            {m.overdue && <span className="warning"><span aria-hidden="true">⚠</span> {t('milestones.overdue')}</span>}
            {canEdit && !m.reachedOn && <ReachButton activityId={activity.id} milestone={m} onReached={reload} />}
          </li>
        ))}
      </ul>
      {canEdit && <MilestoneForm activityId={activity.id} onAdded={reload} />}
    </section>
  );
}

function ReachButton({ activityId, milestone, onReached }: { activityId: string; milestone: Activity['milestones'][number]; onReached: () => void }) {
  const { t } = useI18n();
  const { problems, formProps } = useSubmit(async () => {
    await send(api.PUT('/api/activities/{id}/milestones/{milestoneId}/reached', { params: { path: { id: activityId, milestoneId: milestone.id } } }));
    onReached();
  });
  return (
    <form {...formProps}>
      <button className="secondary" aria-label={t('milestones.reachLabel', { title: milestone.title })}>{t('milestones.reach')}</button>
      <FormProblems problems={problems} />
    </form>
  );
}

function MilestoneForm({ activityId, onAdded }: { activityId: string; onAdded: () => void }) {
  const { t } = useI18n();
  const [title, setTitle] = useState('');
  const [dueOn, setDueOn] = useState('');
  const { problems, formProps } = useSubmit(async () => {
    await send(api.POST('/api/activities/{id}/milestones', { params: { path: { id: activityId } }, body: { title, dueOn: dueOn || null } }));
    setTitle('');
    setDueOn('');
    onAdded();
  });
  return (
    <form {...formProps} aria-label={t('milestones.add')}>
      <Field label={t('milestones.name')} name="title" problems={problems}>
        {(props) => <input {...props} value={title} onChange={(e) => { setTitle(e.target.value); }} />}
      </Field>
      <Field label={t('milestones.dueOn')} name="dueOn" problems={problems}>
        {(props) => <input {...props} type="date" value={dueOn} onChange={(e) => { setDueOn(e.target.value); }} />}
      </Field>
      <FormProblems problems={problems} />
      <button>{t('milestones.add')}</button>
    </form>
  );
}

/** REQ-010 */
function Results({ activity, reload }: Part) {
  const { t, date } = useI18n();
  const { canEdit } = useSession();
  return (
    <section className="card" aria-labelledby="results">
      <h2 id="results">{t('results.title')}</h2>
      {activity.results.length === 0 && <p>{t('results.none')}</p>}
      <ul className="entries">
        {activity.results.map((r) => <li key={r.id}><span>{r.text}</span><span className="muted">{date(r.date)}</span></li>)}
      </ul>
      {canEdit && <ResultForm activityId={activity.id} onAdded={reload} />}
    </section>
  );
}

function ResultForm({ activityId, onAdded }: { activityId: string; onAdded: () => void }) {
  const { t } = useI18n();
  const { today } = useSession().session;
  const [text, setText] = useState('');
  const [day, setDay] = useState(today);
  const { problems, formProps } = useSubmit(async () => {
    await send(api.POST('/api/activities/{id}/results', { params: { path: { id: activityId } }, body: { text, date: day || null } }));
    setText('');
    onAdded();
  });
  return (
    <form {...formProps} aria-label={t('results.add')}>
      <Field label={t('results.text')} name="text" problems={problems}>
        {(props) => <textarea {...props} rows={2} value={text} onChange={(e) => { setText(e.target.value); }} />}
      </Field>
      <Field label={t('results.date')} name="date" problems={problems}>
        {(props) => <input {...props} type="date" value={day} onChange={(e) => { setDay(e.target.value); }} />}
      </Field>
      <FormProblems problems={problems} />
      <button>{t('results.add')}</button>
    </form>
  );
}
