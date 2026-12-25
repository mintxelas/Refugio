import { useFocusEffect } from 'expo-router';
import { useCallback, useRef, useState } from 'react';
import type { Page } from '@shared/types';
import { useSessionGuard } from '@/hooks/use-session-guard';

/**
 * Infinite scroll over a paged endpoint. `key` identifies the query (search, filters): when it
 * changes, and when the screen regains focus after an edit or a delete, the list starts again
 * from page 1; answers for an older load (an older number) are dropped. `reload` starts again too.
 */
export function usePagedList<T>(key: string, fetchPage: (page: number) => Promise<Page<T>>) {
  const guard = useSessionGuard();
  const [items, setItems] = useState<T[]>([]);
  const [total, setTotal] = useState(0);
  const [pageNumber, setPageNumber] = useState(0);
  const [loading, setLoading] = useState(true);
  const [failed, setFailed] = useState(false);
  const current = useRef(0);

  const load = (forKey: number, page: number) => {
    setLoading(true);
    guard(fetchPage(page))
      .then(result => {
        if (current.current !== forKey) return;
        setItems(prev => (page === 1 ? result.items : [...prev, ...result.items]));
        setTotal(result.totalCount);
        setPageNumber(page);
        setFailed(false);
      })
      .catch(() => current.current === forKey && setFailed(true))
      .finally(() => current.current === forKey && setLoading(false));
  };

  const reload = () => {
    current.current += 1;
    load(current.current, 1);
  };

  useFocusEffect(useCallback(() => {
    reload();
    // fetchPage changes with key; key is the whole query.
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [key]));

  const loadMore = () => {
    if (!loading && !failed && items.length < total) load(current.current, pageNumber + 1);
  };

  return { items, loading, failed, loadMore, reload };
}
