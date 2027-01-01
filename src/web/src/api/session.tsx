import { createContext, use } from 'react';
import type { Session } from './client';

type SessionState = { session: Session; signOut: () => void };

export const SessionContext = createContext<SessionState | null>(null);

export function useSession() {
  const value = use(SessionContext);
  if (!value) throw new Error('useSession needs a signed-in person');
  const { role } = value.session;
  // This only hides what a person cannot use. The API enforces the roles (REQ-001-AC3).
  return { ...value, canEdit: role !== 'Viewer', isLead: role === 'Lead' };
}
