import { useEffect, useId, useRef, useState, type ReactNode, type SubmitEvent } from 'react';
import { ApiError, type Problem } from '../api/client';
import { errorKey, useI18n } from '../i18n/i18n';

/** Sends a form, keeps the problems of the API and moves the focus to the first wrong field. */
export function useSubmit(action: () => Promise<void>) {
  const [problems, setProblems] = useState<Problem[]>([]);
  const [busy, setBusy] = useState(false);
  const form = useRef<HTMLFormElement>(null);

  useEffect(() => {
    if (problems.length > 0) form.current?.querySelector<HTMLElement>('[aria-invalid="true"]')?.focus();
  }, [problems]);

  const submit = async (event?: SubmitEvent) => {
    event?.preventDefault();
    if (busy) return;
    setBusy(true);
    setProblems([]);
    try {
      await action();
    } catch (error) {
      setProblems(error instanceof ApiError ? error.problems : [{ field: '', code: 'request.failed' }]);
    }
    setBusy(false);
  };

  return {
    problems,
    clear: () => {
      setProblems([]);
    },
    formProps: { ref: form, noValidate: true, onSubmit: (event: SubmitEvent) => void submit(event) },
  };
}

type ControlProps = { id: string; 'aria-describedby': string; 'aria-invalid': boolean };

export function Field({ label, name, problems, hint, children }: {
  label: string;
  name: string;
  problems: Problem[];
  hint?: string;
  children: (props: ControlProps) => ReactNode;
}) {
  const { t } = useI18n();
  const id = useId();
  const problem = problems.find((p) => p.field === name);
  return (
    <div className="field">
      <label htmlFor={id}>{label}</label>
      {children({ id, 'aria-describedby': `${id}-hint ${id}-error`, 'aria-invalid': problem !== undefined })}
      <p className="hint" id={`${id}-hint`}>{hint}</p>
      <p className="error" id={`${id}-error`}>{problem && t(errorKey(problem.code))}</p>
    </div>
  );
}

/** Problems that do not belong to a field. */
export function FormProblems({ problems }: { problems: Problem[] }) {
  const { t } = useI18n();
  return (
    <div role="alert">
      {problems.filter((p) => p.field === '').map((p) => <p className="error" key={p.code}>{t(errorKey(p.code))}</p>)}
    </div>
  );
}
