import { useRouter } from 'expo-router';
import { useState } from 'react';
import { ScrollView, StyleSheet, Text } from 'react-native';
import { dogsApi } from '@shared/api/dogs';
import type { MedicationDto } from '@shared/types';
import { DateField } from '@/components/date-field';
import { FormErrors, TextField } from '@/components/fields';
import { form } from '@/components/form-styles';
import { Loading } from '@/components/loading';
import { PrimaryButton } from '@/components/primary-button';
import { SwitchField } from '@/components/switch-field';
import { useLoad } from '@/hooks/use-load';
import { useSessionGuard } from '@/hooks/use-session-guard';
import { orNull, validateMedication } from '@/screens/health/rules';
import { colors, spacing } from '@/theme';

const formOf = (m: MedicationDto) => ({
  name: m.name, dosage: m.dosage, frequency: m.frequency,
  startDate: m.startDate.slice(0, 10), endDate: m.endDate?.slice(0, 10) ?? '',
});
type Fields = ReturnType<typeof formOf>;

export function MedicationEdit({ dogId, medicationId }: { dogId: number; medicationId: number }) {
  const { data, loading, failed } = useLoad(() => dogsApi.getMedication(medicationId), [medicationId]);

  if (loading) return <Loading />;
  if (failed || !data) return <Text style={[form.error, styles.message]}>Medicamento no encontrado.</Text>;
  return <EditView dogId={dogId} medication={data} />;
}

function EditView({ dogId, medication }: { dogId: number; medication: MedicationDto }) {
  const router = useRouter();
  const guard = useSessionGuard();
  const [fields, setFields] = useState(formOf(medication));
  const [isActive, setActive] = useState(medication.isActive);
  const [errors, setErrors] = useState<string[]>([]);
  const [saving, setSaving] = useState(false);
  const set = (field: keyof Fields) => (value: string) => setFields(f => ({ ...f, [field]: value }));

  const save = async () => {
    const errs = validateMedication(fields);
    setErrors(errs);
    if (errs.length) return;
    setSaving(true);
    try {
      await guard(dogsApi.updateMedication(medication.id, {
        name: fields.name.trim(), dosage: fields.dosage.trim(), frequency: fields.frequency.trim(),
        startDate: fields.startDate, endDate: orNull(fields.endDate), isActive,
      }));
      router.dismissTo(`/dogs/${dogId}`);
    } catch {
      setErrors(['Error al guardar.']);
      setSaving(false);
    }
  };

  return (
    <ScrollView style={styles.page} contentContainerStyle={styles.content} keyboardShouldPersistTaps="handled">
      <FormErrors errors={errors} />
      <TextField label="Nombre" required value={fields.name} onChange={set('name')} />
      <TextField label="Dosis" required placeholder="ej. 10mg" value={fields.dosage} onChange={set('dosage')} />
      <TextField label="Frecuencia" required placeholder="ej. Una vez al día" value={fields.frequency} onChange={set('frequency')} />
      <DateField label="Fecha de inicio" value={fields.startDate} onChange={set('startDate')} />
      <DateField label="Fecha de fin" value={fields.endDate} onChange={set('endDate')} />
      <SwitchField label="Activo" value={isActive} onChange={setActive} />
      <PrimaryButton label="Guardar" busy={saving} onPress={save} />
    </ScrollView>
  );
}

const styles = StyleSheet.create({
  page: { flex: 1, backgroundColor: colors.background },
  content: { padding: spacing.marginMobile, gap: spacing.sm },
  message: { margin: spacing.marginMobile },
});
