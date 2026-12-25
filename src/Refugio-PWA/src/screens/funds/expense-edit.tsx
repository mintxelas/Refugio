import { useRouter } from 'expo-router';
import { useState } from 'react';
import { StyleSheet, Text } from 'react-native';
import { actionErrorMessage } from '@shared/api/errors';
import { financeApi } from '@shared/api/finance';
import { localDate } from '@shared/dates';
import { formatEuro } from '@shared/format';
import { EXPENSE_CATEGORY_LABELS } from '@shared/labels';
import { taxLineError, taxLinesTotal, type TaxLineInput } from '@shared/taxLines';
import type { ExpenseCategory, ExpenseDto, ExpensePhotoDto } from '@shared/types';
import { useAuth } from '@/auth/auth-context';
import { DateField } from '@/components/date-field';
import { ChoiceField, DecimalField, TextField } from '@/components/fields';
import { form } from '@/components/form-styles';
import { Loading } from '@/components/loading';
import { confirm } from '@/confirm';
import { useLoad } from '@/hooks/use-load';
import { useSessionGuard } from '@/hooks/use-session-guard';
import { pickPhotos, type PhotoSource } from '@/photo-picker';
import { EditPage } from '@/screens/funds/edit-page';
import { Receipts } from '@/screens/funds/receipts';
import { fundsTab, isPositiveAmount } from '@/screens/funds/rules';
import { TaxLines, emptyTaxLine } from '@/screens/funds/tax-lines';
import { spacing } from '@/theme';

const categories = (Object.keys(EXPENSE_CATEGORY_LABELS) as ExpenseCategory[]).map(c => ({ value: c, label: EXPENSE_CATEGORY_LABELS[c] }));

const formOf = (e: ExpenseDto | null) => ({
  description: e?.description ?? '', amount: e ? String(e.amount) : '', category: e?.category ?? 'Other',
  notes: e?.notes ?? '', date: e ? e.date.slice(0, 10) : localDate(new Date()),
});
type ExpenseForm = ReturnType<typeof formOf>;

const linesOf = (e: ExpenseDto | null): TaxLineInput[] => (e?.taxLines?.length
  ? e.taxLines.map(t => ({ ivaRate: String(t.ivaRate), taxBase: String(t.taxBase), ivaAmount: String(t.ivaAmount) }))
  : [emptyTaxLine()]);

/** A new expense (no id) or an existing one with its receipts. */
export function ExpenseEdit({ expenseId }: { expenseId: number | null }) {
  const { data, loading, failed } = useLoad<[ExpenseDto | null, ExpensePhotoDto[]]>(
    () => (expenseId
      ? Promise.all([financeApi.getExpense(expenseId), financeApi.getExpensePhotos(expenseId)])
      : Promise.resolve([null, []])),
    [expenseId]);

  if (loading) return <Loading />;
  if (failed || !data) return <Text style={[form.error, styles.message]}>Gasto no encontrado.</Text>;
  return <EditView expenseId={expenseId} expense={data[0]} initialPhotos={data[1]} />;
}

function EditView({ expenseId, expense, initialPhotos }: {
  expenseId: number | null;
  expense: ExpenseDto | null;
  initialPhotos: ExpensePhotoDto[];
}) {
  const router = useRouter();
  const guard = useSessionGuard();
  const isManager = useAuth().user?.role === 'Manager';
  const [fields, setFields] = useState(formOf(expense));
  const [lines, setLines] = useState(linesOf(expense));
  const [lineErrors, setLineErrors] = useState<(string | null)[]>([]);
  const [photos, setPhotos] = useState(initialPhotos);
  const [errors, setErrors] = useState<string[]>([]);
  const [saving, setSaving] = useState(false);
  const set = <K extends keyof ExpenseForm>(field: K) => (value: ExpenseForm[K]) => setFields(f => ({ ...f, [field]: value }));

  const validate = () => {
    const errs: string[] = [];
    if (!fields.description.trim()) errs.push('La descripción es obligatoria.');
    if (!isPositiveAmount(fields.amount)) errs.push('El importe debe ser mayor que 0.');
    const rowErrors = lines.map(taxLineError);
    setLineErrors(rowErrors);
    if (rowErrors.some(e => e !== null)) errs.push('Corrige los errores de las líneas de IVA antes de guardar.');
    else {
      const total = taxLinesTotal(lines.map(l => ({ taxBase: parseFloat(l.taxBase), ivaAmount: parseFloat(l.ivaAmount) })));
      if (Math.round(parseFloat(fields.amount) * 100) !== Math.round(total * 100))
        errs.push(`El importe debe ser igual a la suma de base e IVA de las líneas: ${formatEuro(total)}.`);
    }
    return errs;
  };

  const save = async () => {
    const errs = validate();
    setErrors(errs);
    if (errs.length) return;
    setSaving(true);
    const body = {
      description: fields.description.trim(), amount: parseFloat(fields.amount), category: fields.category,
      notes: fields.notes.trim() || null, date: fields.date,
      taxLines: lines.map(l => ({ ivaRate: parseFloat(l.ivaRate), taxBase: parseFloat(l.taxBase), ivaAmount: parseFloat(l.ivaAmount) })),
    };
    try {
      await guard(expenseId ? financeApi.updateExpense(expenseId, body) : financeApi.createExpense(body));
      router.dismissTo(fundsTab('expenses'));
    } catch {
      setErrors(['Error al guardar.']);
      setSaving(false);
    }
  };

  const addReceipts = async (id: number, source: PhotoSource) => {
    const upload = await pickPhotos(source);
    if (!upload) return;
    try {
      await guard(financeApi.uploadExpensePhotos(id, upload));
      setPhotos(await guard(financeApi.getExpensePhotos(id)));
    } catch {
      setErrors(['Error al subir las fotos.']);
    }
  };

  const removeReceipt = async (photoId: number) => {
    if (!(await confirm('¿Eliminar esta foto?'))) return;
    try {
      await guard(financeApi.deleteExpensePhoto(photoId));
      setPhotos(ps => ps.filter(p => p.id !== photoId));
    } catch (e) {
      setErrors([actionErrorMessage(e)]);
    }
  };

  return (
    <EditPage errors={errors} saving={saving} onSave={save}
      after={expenseId ? (
        <Receipts photos={photos} canRemove={isManager} onAdd={source => addReceipts(expenseId, source)} onRemove={removeReceipt} />
      ) : null}>
      <TextField label="Descripción" required value={fields.description} onChange={set('description')} />
      <DecimalField label="Importe" required value={fields.amount} onChange={set('amount')} />
      <ChoiceField label="Categoría" value={fields.category} choices={categories} onChange={set('category')} />
      <DateField label="Fecha" value={fields.date} onChange={set('date')} />
      <TextField label="Notas" multiline value={fields.notes} onChange={set('notes')} />
      <TaxLines lines={lines} errors={lineErrors} onChange={setLines} />
    </EditPage>
  );
}

const styles = StyleSheet.create({ message: { margin: spacing.marginMobile } });
