import { ApiError } from '@shared/api/client';
import { useAuth } from '@/auth/auth-context';

/** Wraps an API call: a 401 means the session is gone, so the login screen shows; the error still propagates. */
export function useSessionGuard() {
  const { expire } = useAuth();
  return <T,>(call: Promise<T>): Promise<T> => call.catch((e: unknown) => {
    if (e instanceof ApiError && e.status === 401) expire();
    throw e;
  });
}
