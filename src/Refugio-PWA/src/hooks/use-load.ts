import { useFocusEffect } from 'expo-router';
import { useCallback, useState, type DependencyList } from 'react';
import { useSessionGuard } from '@/hooks/use-session-guard';

/**
 * Loads when the screen gains focus and again whenever it regains it, so a screen shows what an
 * edit pushed over it saved (the web loads anew on every navigation). `deps` are the load's inputs.
 */
export function useLoad<T>(load: () => Promise<T>, deps: DependencyList) {
  const guard = useSessionGuard();
  const [data, setData] = useState<T | null>(null);
  const [loading, setLoading] = useState(true);
  const [failed, setFailed] = useState(false);

  useFocusEffect(useCallback(() => {
    let current = true;
    guard(load())
      .then(result => current && (setData(result), setFailed(false)))
      .catch(() => current && setFailed(true))
      .finally(() => current && setLoading(false));
    return () => { current = false; };
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, deps));

  return { data, setData, loading, failed };
}
