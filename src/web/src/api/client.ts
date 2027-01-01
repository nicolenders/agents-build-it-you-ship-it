import createClient from 'openapi-fetch';
import type { components, paths } from './schema';

type Schemas = components['schemas'];
export type Problem = Schemas['Problem'];
export type Role = Schemas['Role'];
export type Session = Schemas['SessionResponse'];
export type Person = Schemas['PersonResponse'];
export type Activity = Schemas['ActivityResponse'];
export type ActivitySummary = Schemas['ActivitySummary'];
export type ActivityInput = Schemas['ActivityRequest'];
export type KeyFigure = Schemas['KeyFigureResponse'];

// The lists are typed with the contract: a value that the API drops does not compile any more.
export const STREAMS = ['Training', 'Tools', 'Processes', 'Governance'] as const satisfies Schemas['Workstream'][];
export const STATES = ['Planned', 'Active', 'Done', 'Stopped'] as const satisfies Schemas['ActivityState'][];

/** All paths and bodies come from src/api/openapi.json. The function is looked up late, so that tests can replace it. */
export const api = createClient<paths>({ baseUrl: globalThis.location.origin, fetch: (request) => globalThis.fetch(request) });

export class ApiError extends Error {
  constructor(
    readonly status: number,
    readonly problems: Problem[],
    /** The value that is already stored, if the API has answered with value.exists. */
    readonly current?: number,
  ) {
    super(problems.map((problem) => problem.code).join(', '));
  }
}

type Answer<T> = { data?: T; error?: unknown; response: Response };

/** Returns the data of an answer or throws an ApiError, also if the server cannot be reached. */
export async function send<T>(request: Promise<Answer<T>>): Promise<T> {
  let answer: Answer<T>;
  try {
    answer = await request;
  } catch {
    throw new ApiError(0, [{ field: '', code: 'request.failed' }]);
  }
  if (answer.response.ok) return answer.data as T;
  const body = answer.error as { errors?: Problem[]; current?: number } | undefined;
  throw new ApiError(answer.response.status, body?.errors ?? [{ field: '', code: 'request.failed' }], body?.current);
}
