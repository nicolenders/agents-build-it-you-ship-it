import { useCallback, useEffect, useState } from 'react';
import { ApiError } from './client';

type State<T> = { load: () => Promise<T>; data?: T; error?: ApiError };

/**
 * Loads data when the page opens and when the loader changes. Pass a loader from useCallback.
 * An answer that arrives after the loader has changed is ignored.
 */
export function useData<T>(load: () => Promise<T>) {
  const [state, setState] = useState<State<T>>({ load });
  const [round, setRound] = useState(0);

  useEffect(() => {
    let current = true;
    load().then(
      (data) => {
        if (current) setState({ load, data });
      },
      (error: unknown) => {
        if (current) setState({ load, error: error instanceof ApiError ? error : new ApiError(0, []) });
      },
    );
    return () => {
      current = false;
    };
  }, [load, round]);

  const reload = useCallback(() => {
    setRound((n) => n + 1);
  }, []);
  // Old data stays visible while the same loader runs again, but never for another loader.
  return state.load === load ? { data: state.data, error: state.error, reload } : { reload };
}
