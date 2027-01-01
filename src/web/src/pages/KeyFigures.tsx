import { useCallback, useState } from 'react';
import { Link } from 'react-router';
import { api, send } from '../api/client';
import { useSession } from '../api/session';
import { useData } from '../api/useData';
import { Field, FormProblems, useSubmit } from '../components/Form';
import { Loaded } from '../components/Page';
import { useNumberText } from '../components/useNumberText';
import { useI18n } from '../i18n/i18n';

/** REQ-006: the key figures of an activity. */
export function KeyFigures({ activityId }: { activityId: string }) {
  const { t, value } = useI18n();
  const { isLead } = useSession();
  const figures = useData(
    useCallback(() => send(api.GET('/api/activities/{activityId}/key-figures', { params: { path: { activityId } } })), [activityId]),
  );
  return (
    <section className="card" aria-labelledby="key-figures">
      <h2 id="key-figures">{t('keyFigures.title')}</h2>
      <Loaded from={figures}>
        {(list) => (
          <>
            {list.length === 0 && <p>{t('keyFigures.none')}</p>}
            <ul className="entries">
              {list.map((k) => (
                <li key={k.id}>
                  <Link to={`/key-figures/${k.id}`}>{k.name}</Link>
                  <span>{t('keyFigures.range', { baseline: value(k.baseline, k.unit), target: value(k.target, k.unit) })}</span>
                </li>
              ))}
            </ul>
          </>
        )}
      </Loaded>
      {isLead && <KeyFigureForm activityId={activityId} onAdded={figures.reload} />}
    </section>
  );
}

function KeyFigureForm({ activityId, onAdded }: { activityId: string; onAdded: () => void }) {
  const { t } = useI18n();
  const [name, setName] = useState('');
  const [unit, setUnit] = useState('');
  const baseline = useNumberText();
  const target = useNumberText();
  const { problems, formProps } = useSubmit(async () => {
    const body = { name, unit, baseline: baseline.number, target: target.number };
    await send(api.POST('/api/activities/{activityId}/key-figures', { params: { path: { activityId } }, body }));
    setName('');
    setUnit('');
    baseline.clear();
    target.clear();
    onAdded();
  });
  return (
    <form {...formProps} aria-label={t('keyFigures.add')}>
      <Field label={t('keyFigures.name')} name="name" problems={problems}>
        {(props) => <input {...props} value={name} onChange={(e) => { setName(e.target.value); }} />}
      </Field>
      <div className="side-by-side">
        <Field label={t('keyFigures.unit')} name="unit" problems={problems}>
          {(props) => <input {...props} value={unit} onChange={(e) => { setUnit(e.target.value); }} />}
        </Field>
        <Field label={t('keyFigures.baseline')} name="baseline" problems={problems}>
          {(props) => <input {...props} {...baseline.inputProps} />}
        </Field>
        <Field label={t('keyFigures.target')} name="target" problems={problems}>
          {(props) => <input {...props} {...target.inputProps} />}
        </Field>
      </div>
      <FormProblems problems={problems} />
      <button>{t('keyFigures.add')}</button>
    </form>
  );
}
