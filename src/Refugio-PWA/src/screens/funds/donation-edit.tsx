import { useRouter } from 'expo-router';
import { useState } from 'react';
import { StyleSheet, Text } from 'react-native';
import { financeApi } from '@shared/api/finance';
import { localDate } from '@shared/dates';
import { DONATION_CATEGORY_LABELS } from '@shared/labels';
import type { DonationCategory, DonationDto } from '@shared/types';
import { useAuth } from '@/auth/auth-context';
import { DateField } from '@/components/date-field';
import { ChoiceField, DecimalField, TextField } from '@/components/fields';
import { form } from '@/components/form-styles';
import { Loading } from '@/components/loading';
import { useLoad } from '@/hooks/use-load';
import { useSessionGuard } from '@/hooks/use-session-guard';
import { EditPage } from '@/screens/funds/edit-page';
import { fundsTab, isPositiveAmount } from '@/screens/funds/rules';
import { spacing } from '@/theme';

const categories = (Object.keys(DONATION_CATEGORY_LABELS) as DonationCategory[]).map(c => ({ value: c, label: DONATION_CATEGORY_LABELS[c] }));

const formOf = (d: DonationDto | null) => ({
  donorName: d?.donorName ?? '', amount: d ? String(d.amount) : '', category: d?.category ?? 'OneTime',
  notes: d?.notes ?? '', taxId: d?.taxId ?? '', date: d ? d.date.slice(0, 10) : localDate(new Date()),
});
type DonationForm = ReturnType<typeof formOf>;

/** A new donation (no id) or an existing one. */
export function DonationEdit({ donationId }: { donationId: number | null }) {
  const { data, loading, failed } = useLoad(
    () => (donationId ? financeApi.getDonation(donationId) : Promise.resolve(null)), [donationId]);

  if (loading) return <Loading />;
  if (failed) return <Text style={[form.error, styles.message]}>Donación no encontrada.</Text>;
  return <EditView donationId={donationId} initial={formOf(data)} />;
}

function EditView({ donationId, initial }: { donationId: number | null; initial: DonationForm }) {
  const router = useRouter();
  const guard = useSessionGuard();
  // The API withholds a stored tax ID from non-managers, so only a new donation takes one from them.
  const isManager = useAuth().user?.role === 'Manager';
  const showTaxId = !donationId || isManager;
  const [fields, setFields] = useState(initial);
  const [errors, setErrors] = useState<string[]>([]);
  const [saving, setSaving] = useState(false);
  const set = <K extends keyof DonationForm>(field: K) => (value: DonationForm[K]) => setFields(f => ({ ...f, [field]: value }));

  const save = async () => {
    const errs: string[] = [];
    if (!fields.donorName.trim()) errs.push('El nombre del donante es obligatorio.');
    if (!isPositiveAmount(fields.amount)) errs.push('El importe debe ser mayor que 0.');
    setErrors(errs);
    if (errs.length) return;
    setSaving(true);
    const body = {
      donorName: fields.donorName.trim(), amount: parseFloat(fields.amount), category: fields.category,
      notes: fields.notes.trim() || null, taxId: fields.taxId.trim() || null, date: fields.date,
    };
    try {
      await guard(donationId ? financeApi.updateDonation(donationId, body) : financeApi.createDonation(body));
      router.dismissTo(fundsTab('donations'));
    } catch {
      setErrors(['Error al guardar.']);
      setSaving(false);
    }
  };

  return (
    <EditPage errors={errors} saving={saving} onSave={save}>
      <TextField label="Nombre del donante" required value={fields.donorName} onChange={set('donorName')} />
      <DecimalField label="Importe" required value={fields.amount} onChange={set('amount')} />
      <ChoiceField label="Categoría" value={fields.category} choices={categories} onChange={set('category')} />
      <DateField label="Fecha" value={fields.date} onChange={set('date')} />
      {showTaxId ? <TextField label="NIF / CIF" autoCapitalize="characters" value={fields.taxId} onChange={set('taxId')} /> : null}
      <TextField label="Notas" multiline value={fields.notes} onChange={set('notes')} />
    </EditPage>
  );
}

const styles = StyleSheet.create({ message: { margin: spacing.marginMobile } });
