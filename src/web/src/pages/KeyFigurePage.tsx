import { useCallback, useEffect, useRef, useState } from 'react';
import { flushSync } from 'react-dom';
import { Link, useParams } from 'react-router';
import { api, ApiError, send, type KeyFigure } from '../api/client';
import { useSession } from '../api/session';
import { useData } from '../api/useData';
import { Chart } from '../components/Chart';
import { Field, FormProblems, useSubmit } from '../components/Form';
import { Loaded, PageTitle } from '../components/Page';
import { useNumberText } from '../components/useNumberText';
import { addMonths } from '../i18n/format';
import { useI18n } from '../i18n/i18n';

const EARLIER_MONTHS = 24;

/** REQ-008 and REQ-007 */
export function KeyFigurePage() {
  const { id = '' } = useParams();
  const { t, value } = useI18n();
  const { isLead } = useSession();
  const figure = useData(useCallback(() => send(api.GET('/api/key-figures/{id}', { params: { path: { id } } })), [id]));
  return (
    <Loaded from={figure}>
      {(k) => (
        <>
          <p><Link to={`/activities/${k.activityId}`}>← {k.activityTitle}</Link></p>
          <PageTitle>{k.name}</PageTitle>
          <p className="muted">{t('keyFigures.range', { baseline: value(k.baseline, k.unit), target: value(k.target, k.unit) })}</p>
          <div className="columns wide-first">
            <Values figure={k} />
            {isLead && <RecordForm figure={k} onSaved={figure.reload} />}
          </div>
        </>
      )}
    </Loaded>
  );
}

function Values({ figure }: { figure: KeyFigure }) {
  const { t, value, month } = useI18n();
  return (
    <section className="card" aria-labelledby="values">
      <h2 id="values">{t('values.title')}</h2>
      {figure.values.length === 0 ? <p>{t('values.none')}</p> : (
        <>
          <Chart figure={figure} />
          <table>
            <caption>{t('values.table')}</caption>
            <thead><tr><th scope="col">{t('values.month')}</th><th scope="col">{t('values.value')}</th><th scope="col">{t('values.savedBy')}</th></tr></thead>
            <tbody>
              {figure.values.map((v) => (
                <tr key={v.month}><th scope="row">{month(v.month)}</th><td>{value(v.value, figure.unit)}</td><td>{v.recordedBy}</td></tr>
              ))}
            </tbody>
          </table>
        </>
      )}
    </section>
  );
}

type Replacement = { month: string; old: number; new: number };

function RecordForm({ figure, onSaved }: { figure: KeyFigure; onSaved: () => void }) {
  const { t, value, month: monthName } = useI18n();
  const { thisMonth } = useSession().session;
  const [month, setMonth] = useState(thisMonth);
  const input = useNumberText();
  const [replacement, setReplacement] = useState<Replacement>();
  const [saved, setSaved] = useState(false);
  const monthField = useRef<HTMLSelectElement>(null);
  const valueField = useRef<HTMLInputElement>(null);

  const showFormAgain = (field: HTMLElement | null) => {
    // A hidden field cannot get the focus, so the form has to be back first.
    flushSync(() => {
      setReplacement(undefined);
    });
    field?.focus();
  };

  const store = async (target: string, number: number | null, replaces: number | null) => {
    setSaved(false);
    try {
      await send(api.PUT('/api/key-figures/{id}/values/{month}', { params: { path: { id: figure.id, month: target } }, body: { value: number, replaces } }));
    } catch (error) {
      // The API knows the newest value, also if somebody else has saved one a moment ago.
      if (error instanceof ApiError && error.current !== undefined && number !== null) {
        setReplacement({ month: target, old: error.current, new: number });
        return;
      }
      setReplacement(undefined);
      throw error;
    }
    setSaved(true);
    input.clear();
    onSaved();
    if (replaces !== null) showFormAgain(monthField.current);
  };
  const { problems, formProps } = useSubmit(() => store(month, input.number, null));
  const replace = useSubmit(async () => {
    if (replacement) await store(replacement.month, replacement.new, replacement.old);
  });
  const keep = () => {
    showFormAgain(valueField.current);
  };

  // One month ahead is offered on purpose: the message explains the rule better than a missing month.
  const months = Array.from({ length: EARLIER_MONTHS + 2 }, (_, index) => addMonths(thisMonth, 1 - index));
  return (
    <section className="card" aria-labelledby="record">
      <h2 id="record">{t('record.title')}</h2>
      <form {...formProps} aria-labelledby="record" hidden={replacement !== undefined}>
        <Field label={t('values.month')} name="month" problems={problems}>
          {(props) => (
            <select {...props} ref={monthField} value={month} onChange={(e) => { setMonth(e.target.value); }}>
              {months.map((m) => <option key={m} value={m}>{monthName(m)}</option>)}
            </select>
          )}
        </Field>
        <Field label={t('record.value', { unit: figure.unit })} name="value" problems={problems}>
          {(props) => <input {...props} ref={valueField} {...input.inputProps} />}
        </Field>
        <FormProblems problems={problems} />
        <button>{t('record.save')}</button>
      </form>
      {replacement && (
        <form {...replace.formProps}>
          <Question>{t('record.question', { month: monthName(replacement.month), old: value(replacement.old, figure.unit), new: value(replacement.new, figure.unit) })}</Question>
          <div className="buttons">
            <button>{t('record.replace')}</button>
            <button type="button" className="secondary" onClick={keep}>{t('record.keep', { old: value(replacement.old, figure.unit) })}</button>
          </div>
        </form>
      )}
      <FormProblems problems={replace.problems} />
      <p role="status" className="saved">{saved && t('record.saved')}</p>
    </section>
  );
}

/** Gets the focus when it appears, so that screen readers read it aloud. */
function Question({ children }: { children: string }) {
  const element = useRef<HTMLParagraphElement>(null);
  useEffect(() => {
    element.current?.focus();
  }, []);
  return <p ref={element} tabIndex={-1}>{children}</p>;
}
