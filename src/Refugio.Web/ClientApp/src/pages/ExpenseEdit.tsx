import { useEffect, useRef, useState } from 'react';
import { Link, useNavigate, useParams } from 'react-router-dom';
import { financeApi } from '../api/finance';
import { useAuth } from '../auth/AuthContext';
import { LoadingSpinner } from '../components/LoadingSpinner';
import { ErrorMessage } from '../components/ErrorMessage';
import { actionErrorMessage } from '../api/errors';
import type { ExpensePhotoDto, ExpenseCategory } from '../types';
import { EXPENSE_CATEGORY_LABELS } from '../labels';
import { expectedIvaAmount, taxLinesTotal } from '../taxLines';
import { formatEuro } from '../format';
import { localDate } from '../dates';

const CATEGORIES: ExpenseCategory[] = ['Medical', 'Food', 'Facilities', 'Supplies', 'Transport', 'Other'];
const INPUT = 'w-full px-md py-2.5 bg-surface-container border border-outline-variant rounded-lg text-body-md focus:ring-2 focus:ring-primary focus:border-primary transition-all';
const LBL = 'block text-label-md font-label-md text-on-surface mb-1';
const SMALL_INPUT = 'w-full px-2 py-1.5 bg-surface-container border border-outline-variant rounded-md text-body-sm focus:ring-1 focus:ring-primary focus:border-primary transition-all';

type TaxRow = { ivaRate: string; taxBase: string; ivaAmount: string };

const emptyRow = (): TaxRow => ({ ivaRate: '', taxBase: '', ivaAmount: '' });

function validateRow(row: TaxRow): string | null {
  const iva = parseFloat(row.ivaRate);
  const taxBase = parseFloat(row.taxBase);
  const ivaAmount = parseFloat(row.ivaAmount);
  if (isNaN(iva) || isNaN(taxBase) || isNaN(ivaAmount)) return 'Todos los campos son obligatorios.';
  if (taxBase <= 0) return 'La base debe ser mayor que 0.';
  const expected = expectedIvaAmount(iva, taxBase);
  if (expected !== ivaAmount) return `El importe debe ser ${iva}% × Base = ${expected.toFixed(2)}.`;
  return null;
}

export function ExpenseEdit() {
  const { id } = useParams<{ id: string }>();
  const isNew = id === 'new';
  const expenseId = isNew ? 0 : parseInt(id!, 10);
  const navigate = useNavigate();
  const { user } = useAuth();
  const isManager = user?.role === 'Manager';
  const photoRef = useRef<HTMLInputElement>(null);

  const [loading, setLoading] = useState(!isNew);
  const [saving, setSaving] = useState(false);
  const [errors, setErrors] = useState<string[]>([]);
  const [photos, setPhotos] = useState<ExpensePhotoDto[]>([]);
  const [taxLines, setTaxLines] = useState<TaxRow[]>([emptyRow()]);
  const [rowErrors, setRowErrors] = useState<(string | null)[]>([null]);

  const [form, setForm] = useState({
    description: '', amount: '', category: 'Other', notes: '',
    date: localDate(new Date()),
  });

  useEffect(() => {
    if (isNew) return;
    Promise.all([
      financeApi.getExpense(expenseId),
      financeApi.getExpensePhotos(expenseId),
    ])
      .then(([e, p]) => {
        setForm({ description: e.description, amount: String(e.amount), category: e.category, notes: e.notes ?? '', date: e.date.substring(0, 10) });
        setPhotos(p);
        if (e.taxLines?.length) {
          setTaxLines(e.taxLines.map(t => ({
            ivaRate: String(t.ivaRate),
            taxBase: String(t.taxBase),
            ivaAmount: String(t.ivaAmount),
          })));
          setRowErrors(e.taxLines.map(() => null));
        }
      })
      .catch(() => setErrors(['Gasto no encontrado.']))
      .finally(() => setLoading(false));
  }, [expenseId, isNew]);

  const set = (f: string, v: string) => setForm(prev => ({ ...prev, [f]: v }));

  const setRow = (i: number, field: keyof TaxRow, value: string) => {
    setTaxLines(prev => prev.map((r, idx) => idx === i ? { ...r, [field]: value } : r));
  };

  const addRow = () => {
    if (taxLines.length >= 5) return;
    setTaxLines(prev => [...prev, emptyRow()]);
    setRowErrors(prev => [...prev, null]);
  };

  const removeRow = (i: number) => {
    if (taxLines.length <= 1) return;
    setTaxLines(prev => prev.filter((_, idx) => idx !== i));
    setRowErrors(prev => prev.filter((_, idx) => idx !== i));
  };

  const handleSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    const errs: string[] = [];
    if (!form.description.trim()) errs.push('La descripción es obligatoria.');
    if (isNaN(parseFloat(form.amount)) || parseFloat(form.amount) <= 0) errs.push('El importe debe ser mayor que 0.');

    const newRowErrors = taxLines.map(validateRow);
    setRowErrors(newRowErrors);
    if (newRowErrors.some(e => e !== null)) errs.push('Corrige los errores de las líneas de IVA antes de guardar.');
    else {
      const total = taxLinesTotal(taxLines.map(r => ({ taxBase: parseFloat(r.taxBase), ivaAmount: parseFloat(r.ivaAmount) })));
      if (Math.round(parseFloat(form.amount) * 100) !== Math.round(total * 100))
        errs.push(`El importe debe ser igual a la suma de base e IVA de las líneas: ${formatEuro(total)}.`);
    }

    if (errs.length) { setErrors(errs); return; }
    setSaving(true);
    try {
      const body = {
        description: form.description.trim(),
        amount: parseFloat(form.amount),
        category: form.category,
        notes: form.notes.trim() || null,
        date: form.date,
        taxLines: taxLines.map(r => ({
          ivaRate: parseFloat(r.ivaRate),
          taxBase: parseFloat(r.taxBase),
          ivaAmount: parseFloat(r.ivaAmount),
        })),
      };
      if (isNew) await financeApi.createExpense(body);
      else await financeApi.updateExpense(expenseId, body);
      navigate('/funds?tab=expenses');
    } catch {
      setErrors(['Error al guardar.']);
    } finally {
      setSaving(false);
    }
  };

  const handlePhotoUpload = async (e: React.ChangeEvent<HTMLInputElement>) => {
    const files = e.target.files;
    if (!files?.length) return;
    const fd = new FormData();
    Array.from(files).forEach(f => fd.append('Photos', f));
    try {
      await financeApi.uploadExpensePhotos(expenseId, fd);
      const updated = await financeApi.getExpensePhotos(expenseId);
      setPhotos(updated);
    } catch {
      setErrors(['Error al subir las fotos.']);
    }
    e.target.value = '';
  };

  const deletePhoto = async (photoId: number) => {
    if (!confirm('¿Eliminar esta foto?')) return;
    try {
      await financeApi.deleteExpensePhoto(photoId);
      setPhotos(ps => ps.filter(p => p.id !== photoId));
    } catch (e) {
      setErrors([actionErrorMessage(e)]);
    }
  };

  if (loading) return <LoadingSpinner />;

  return (
    <section className="p-margin-desktop max-w-xl mx-auto space-y-lg">
      <div className="flex items-center gap-sm">
        <Link to="/funds?tab=expenses" className="text-on-surface-variant hover:text-primary transition-colors">
          <span className="material-symbols-outlined">arrow_back</span>
        </Link>
        <h2 className="font-headline-xl text-headline-xl text-primary">{isNew ? 'Añadir gasto' : 'Editar gasto'}</h2>
      </div>
      <div className="bg-surface-container-lowest rounded-xl shadow-soft border border-outline-variant/30 p-lg">
        {errors.length > 0 && <div className="mb-md space-y-1">{errors.map((e, i) => <ErrorMessage key={i} message={e} />)}</div>}
        <form onSubmit={handleSubmit} className="space-y-md">
          <div><label className={LBL}>Descripción *</label><input value={form.description} onChange={e => set('description', e.target.value)} className={INPUT} /></div>
          <div className="grid grid-cols-2 gap-md">
            <div><label className={LBL}>Importe *</label><input type="number" step="0.01" min="0" value={form.amount} onChange={e => set('amount', e.target.value)} className={INPUT} /></div>
            <div><label className={LBL}>Categoría</label>
              <select value={form.category} onChange={e => set('category', e.target.value)} className={INPUT}>
                {CATEGORIES.map(c => <option key={c} value={c}>{EXPENSE_CATEGORY_LABELS[c]}</option>)}
              </select>
            </div>
          </div>
          <div><label className={LBL}>Fecha</label><input type="date" value={form.date} onChange={e => set('date', e.target.value)} className={INPUT} /></div>
          <div><label className={LBL}>Notas</label><textarea value={form.notes} onChange={e => set('notes', e.target.value)} rows={2} className={INPUT} /></div>

          {/* Tax lines */}
          <div>
            <div className="flex items-center justify-between mb-2">
              <label className={LBL + ' mb-0'}>Desglose IVA *</label>
              <button
                type="button"
                onClick={addRow}
                disabled={taxLines.length >= 5}
                className="text-label-sm text-primary hover:underline disabled:text-on-surface-variant disabled:no-underline disabled:cursor-not-allowed"
              >
                + Añadir línea
              </button>
            </div>
            <div className="rounded-lg border border-outline-variant overflow-hidden">
              <table className="w-full text-body-sm">
                <thead className="bg-surface-container text-on-surface-variant">
                  <tr>
                    <th className="px-3 py-2 text-left font-label-sm">IVA %</th>
                    <th className="px-3 py-2 text-left font-label-sm">Base</th>
                    <th className="px-3 py-2 text-left font-label-sm">Importe</th>
                    <th className="w-8" />
                  </tr>
                </thead>
                <tbody>
                  {taxLines.map((row, i) => (
                    <tr key={i} className="border-t border-outline-variant/50">
                      <td className="px-2 py-1.5">
                        <input
                          type="number" step="0.01" min="0"
                          value={row.ivaRate}
                          onChange={e => setRow(i, 'ivaRate', e.target.value)}
                          className={SMALL_INPUT}
                          placeholder="21"
                        />
                      </td>
                      <td className="px-2 py-1.5">
                        <input
                          type="number" step="0.01" min="0.01"
                          value={row.taxBase}
                          onChange={e => setRow(i, 'taxBase', e.target.value)}
                          className={SMALL_INPUT}
                          placeholder="0.00"
                        />
                      </td>
                      <td className="px-2 py-1.5">
                        <input
                          type="number" step="0.01" min="0"
                          value={row.ivaAmount}
                          onChange={e => setRow(i, 'ivaAmount', e.target.value)}
                          className={SMALL_INPUT}
                          placeholder="0.00"
                        />
                      </td>
                      <td className="px-2 py-1.5 text-center">
                        <button
                          type="button"
                          onClick={() => removeRow(i)}
                          disabled={taxLines.length <= 1}
                          className="text-error hover:opacity-70 disabled:text-on-surface-variant/40 disabled:cursor-not-allowed"
                          aria-label="Eliminar línea"
                        >
                          <span className="material-symbols-outlined" style={{ fontSize: 16 }}>close</span>
                        </button>
                      </td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
            {rowErrors.map((err, i) => err && (
              <p key={i} className="text-error text-body-sm mt-1">Fila {i + 1}: {err}</p>
            ))}
          </div>

          <div className="flex gap-sm justify-end pt-sm">
            <Link to="/funds?tab=expenses" className="px-md py-3 rounded-lg border border-outline-variant text-body-sm hover:bg-surface-container transition-all">Cancelar</Link>
            <button type="submit" disabled={saving} className="bg-primary text-on-primary px-lg py-3 rounded-lg font-label-md text-label-md hover:brightness-110 disabled:opacity-60 flex items-center gap-sm">
              {saving && <span className="w-4 h-4 border-2 border-on-primary/30 border-t-on-primary rounded-full animate-spin" />}
              Guardar
            </button>
          </div>
        </form>
      </div>

      {/* Photos */}
      {!isNew && (
        <div className="bg-surface-container-lowest rounded-xl shadow-soft border border-outline-variant/30 p-md">
          <div className="flex items-center justify-between mb-md">
            <h3 className="font-headline-md text-headline-md text-on-surface">Justificantes</h3>
            <button onClick={() => photoRef.current?.click()} className="bg-primary text-on-primary px-sm py-1.5 rounded-lg text-label-sm hover:brightness-110 flex items-center gap-xs">
              <span className="material-symbols-outlined" style={{ fontSize: 16 }}>upload</span>Subir
            </button>
            <input ref={photoRef} type="file" accept="image/*" multiple hidden onChange={handlePhotoUpload} />
          </div>
          <div className="flex gap-2 flex-wrap">
            {photos.map(p => (
              <div key={p.id} className="relative group">
                <img src={p.url} alt="" className="w-24 h-24 rounded-lg object-cover" />
                <div className="absolute inset-0 bg-black/40 rounded-lg opacity-0 group-hover:opacity-100 flex items-center justify-center">
                  {isManager && (
                    <button onClick={() => deletePhoto(p.id)} title="Eliminar foto" className="w-6 h-6 bg-error rounded flex items-center justify-center text-on-error">
                      <span className="material-symbols-outlined" style={{ fontSize: 14 }}>delete</span>
                    </button>
                  )}
                </div>
              </div>
            ))}
          </div>
        </div>
      )}
    </section>
  );
}
