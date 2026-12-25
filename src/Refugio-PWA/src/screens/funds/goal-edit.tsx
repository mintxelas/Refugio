import { useRouter } from 'expo-router';
import { useState } from 'react';
import { StyleSheet, Text } from 'react-native';
import { financeApi } from '@shared/api/finance';
import type { GoalDto } from '@shared/types';
import { DateField } from '@/components/date-field';
import { DecimalField, TextField } from '@/components/fields';
import { form } from '@/components/form-styles';
import { Loading } from '@/components/loading';
import { useLoad } from '@/hooks/use-load';
import { useSessionGuard } from '@/hooks/use-session-guard';
import { EditPage } from '@/screens/funds/edit-page';
import { fundsTab, isPositiveAmount } from '@/screens/funds/rules';
import { spacing } from '@/theme';

const formOf = (g: GoalDto | null) => ({
  title: g?.title ?? '', description: g?.description ?? '', targetAmount: g ? String(g.targetAmount) : '',
  currentAmount: g ? String(g.currentAmount) : '0', deadline: g?.deadline?.slice(0, 10) ?? '',
});
type GoalForm = ReturnType<typeof formOf>;

/** A new goal (no id) or an existing one. */
export function GoalEdit({ goalId }: { goalId: number | null }) {
  const { data, loading, failed } = useLoad(() => (goalId ? financeApi.getGoal(goalId) : Promise.resolve(null)), [goalId]);

  if (loading) return <Loading />;
  if (failed) return <Text style={[form.error, styles.message]}>Objetivo no encontrado.</Text>;
  return <EditView goalId={goalId} initial={formOf(data)} />;
}

function EditView({ goalId, initial }: { goalId: number | null; initial: GoalForm }) {
  const router = useRouter();
  const guard = useSessionGuard();
  const [fields, setFields] = useState(initial);
  const [errors, setErrors] = useState<string[]>([]);
  const [saving, setSaving] = useState(false);
  const set = (field: keyof GoalForm) => (value: string) => setFields(f => ({ ...f, [field]: value }));

  const save = async () => {
    const errs: string[] = [];
    if (!fields.title.trim()) errs.push('El título es obligatorio.');
    if (!isPositiveAmount(fields.targetAmount)) errs.push('El importe objetivo debe ser mayor que 0.');
    setErrors(errs);
    if (errs.length) return;
    setSaving(true);
    const body = {
      title: fields.title.trim(), description: fields.description.trim() || null,
      targetAmount: parseFloat(fields.targetAmount), currentAmount: parseFloat(fields.currentAmount) || 0,
      deadline: fields.deadline || null,
    };
    try {
      await guard(goalId ? financeApi.updateGoal(goalId, body) : financeApi.createGoal(body));
      router.dismissTo(fundsTab('goals'));
    } catch {
      setErrors(['Error al guardar.']);
      setSaving(false);
    }
  };

  return (
    <EditPage errors={errors} saving={saving} onSave={save}>
      <TextField label="Título" required value={fields.title} onChange={set('title')} />
      <TextField label="Descripción" multiline value={fields.description} onChange={set('description')} />
      <DecimalField label="Importe objetivo" required value={fields.targetAmount} onChange={set('targetAmount')} />
      <DecimalField label="Importe actual" value={fields.currentAmount} onChange={set('currentAmount')} />
      <DateField label="Fecha límite" value={fields.deadline} onChange={set('deadline')} />
    </EditPage>
  );
}

const styles = StyleSheet.create({ message: { margin: spacing.marginMobile } });
