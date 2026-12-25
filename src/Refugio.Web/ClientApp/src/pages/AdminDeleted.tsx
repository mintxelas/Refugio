import { useEffect, useState } from 'react';
import { useSearchParams } from 'react-router-dom';
import { LoadingSpinner } from '../components/LoadingSpinner';
import { ErrorMessage } from '../components/ErrorMessage';
import { actionErrorMessage } from '../api/errors';
import { DELETED_KINDS, deletedKind, type DeletedRecord, type DeletedTab } from '../deletedRecords';

export function AdminDeleted() {
  const [searchParams, setSearchParams] = useSearchParams();
  const kind = deletedKind(searchParams.get('tab'));

  const [items, setItems] = useState<DeletedRecord[]>([]);
  const [loading, setLoading] = useState(false);

  useEffect(() => {
    let current = true; // a tab chosen meanwhile drops this answer
    setLoading(true);
    setItems([]);
    kind.load().then(rows => current && setItems(rows)).finally(() => current && setLoading(false));
    return () => { current = false; };
  }, [kind]);

  const setTab = (t: DeletedTab) => {
    const p = new URLSearchParams(searchParams);
    p.set('tab', t);
    setSearchParams(p, { replace: true });
  };

  const [error, setError] = useState<string | null>(null);

  // Runs a restore or purge; drops the row only when the server accepted the action.
  const run = async (action: () => Promise<void>, id: number) => {
    setError(null);
    try {
      await action();
      setItems(rows => rows.filter(r => r.id !== id));
    } catch (e) {
      setError(actionErrorMessage(e));
    }
  };
  const restore = (id: number) => run(() => kind.restore(id), id);
  const purge = (id: number) => confirm('¿Eliminar permanentemente?') && run(() => kind.purge(id), id);

  return (
    <section className="p-margin-desktop space-y-lg max-w-screen-xl mx-auto">
      <div className="flex items-center gap-sm">
        <span className="material-symbols-outlined text-error">admin_panel_settings</span>
        <h2 className="font-headline-xl text-headline-xl text-primary">Admin — Registros eliminados</h2>
      </div>

      {/* Tabs */}
      <div className="flex gap-xs border-b border-outline-variant overflow-x-auto">
        {DELETED_KINDS.map(t => (
          <button key={t.key} onClick={() => setTab(t.key)}
            className={`px-md py-3 font-label-md text-label-md transition-all border-b-2 -mb-px whitespace-nowrap ${kind.key === t.key ? 'border-primary text-primary' : 'border-transparent text-on-surface-variant hover:text-on-surface'}`}>
            {t.label}
          </button>
        ))}
      </div>

      {error && <div role="alert"><ErrorMessage message={error} /></div>}

      {loading ? <LoadingSpinner /> : (
        <div className="bg-surface-container-lowest rounded-xl shadow-soft border border-outline-variant/30 overflow-hidden">
          <DeletedTable items={items} columns={kind.columns} renderRow={kind.row}
            onRestore={restore} canRestore={kind.canRestore} onPurge={purge} />
        </div>
      )}
    </section>
  );
}

interface DeletedTableProps<T extends { id: number }> {
  items: T[];
  columns: string[];
  renderRow: (item: T) => string[];
  onRestore: (id: number) => void;
  onPurge: (id: number) => void;
  canRestore?: (item: T) => boolean;
}

function DeletedTable<T extends { id: number }>({
  items, columns, renderRow, onRestore, onPurge, canRestore,
}: DeletedTableProps<T>) {
  if (items.length === 0) {
    return <p className="p-md text-body-sm text-on-surface-variant text-center">No hay registros eliminados.</p>;
  }

  return (
    <table className="w-full">
      <thead className="bg-surface-container">
        <tr>
          {columns.map(c => (
            <th key={c} className="px-md py-3 text-left text-label-md font-label-md text-on-surface-variant">{c}</th>
          ))}
          <th className="px-md py-3 text-right text-label-md font-label-md text-on-surface-variant">Acciones</th>
        </tr>
      </thead>
      <tbody className="divide-y divide-outline-variant/20">
        {items.map(item => (
          <tr key={item.id} className="hover:bg-surface-container/50 transition-colors">
            {renderRow(item).map((cell, i) => (
              <td key={i} className="px-md py-3 text-body-sm">{cell}</td>
            ))}
            <td className="px-md py-3 text-right">
              {(canRestore?.(item) ?? true) && (
                <button onClick={() => onRestore(item.id)}
                  className="text-primary hover:underline text-label-sm mr-3">
                  Restaurar
                </button>
              )}
              <button onClick={() => onPurge(item.id)}
                className="text-error hover:underline text-label-sm">
                Purgar
              </button>
            </td>
          </tr>
        ))}
      </tbody>
    </table>
  );
}
