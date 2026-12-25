import { useRouter } from 'expo-router';
import { useState } from 'react';
import { ScrollView, StyleSheet, Text } from 'react-native';
import { dogsApi } from '@shared/api/dogs';
import { actionErrorMessage } from '@shared/api/errors';
import type { MedicalRecordDto } from '@shared/types';
import { useAuth } from '@/auth/auth-context';
import { DateField } from '@/components/date-field';
import { DeleteButton } from '@/components/delete-button';
import { FormErrors, TextField } from '@/components/fields';
import { form } from '@/components/form-styles';
import { Loading } from '@/components/loading';
import { PrimaryButton } from '@/components/primary-button';
import { confirm } from '@/confirm';
import { useLoad } from '@/hooks/use-load';
import { useSessionGuard } from '@/hooks/use-session-guard';
import { orNull, validateMedicalRecord } from '@/screens/health/rules';
import { colors, spacing } from '@/theme';

const formOf = (r: MedicalRecordDto) => ({
  vetName: r.vetName, diagnosis: r.diagnosis, treatment: r.treatment, notes: r.notes ?? '',
  visitDate: r.visitDate.slice(0, 10), nextVisitDate: r.nextVisitDate?.slice(0, 10) ?? '',
});
type Fields = ReturnType<typeof formOf>;

export function MedicalRecordEdit({ dogId, recordId }: { dogId: number; recordId: number }) {
  const { data, loading, failed } = useLoad(() => dogsApi.getMedicalRecord(recordId), [recordId]);

  if (loading) return <Loading />;
  if (failed || !data) return <Text style={[form.error, styles.message]}>Registro no encontrado.</Text>;
  return <EditView dogId={dogId} record={data} />;
}

function EditView({ dogId, record }: { dogId: number; record: MedicalRecordDto }) {
  const router = useRouter();
  const guard = useSessionGuard();
  const isManager = useAuth().user?.role === 'Manager';
  const [fields, setFields] = useState(formOf(record));
  const [errors, setErrors] = useState<string[]>([]);
  const [saving, setSaving] = useState(false);
  const set = (field: keyof Fields) => (value: string) => setFields(f => ({ ...f, [field]: value }));
  const backToDog = () => router.dismissTo(`/dogs/${dogId}`);

  const save = async () => {
    const errs = validateMedicalRecord(fields);
    setErrors(errs);
    if (errs.length) return;
    setSaving(true);
    try {
      await guard(dogsApi.updateMedicalRecord(record.id, {
        vetName: fields.vetName.trim(), diagnosis: fields.diagnosis.trim(), treatment: fields.treatment.trim(),
        notes: orNull(fields.notes), visitDate: fields.visitDate, nextVisitDate: orNull(fields.nextVisitDate),
      }));
      backToDog();
    } catch {
      setErrors(['Error al guardar.']);
      setSaving(false);
    }
  };

  const remove = async () => {
    if (!(await confirm('¿Eliminar este registro?'))) return;
    try {
      await guard(dogsApi.deleteMedicalRecord(record.id));
      backToDog();
    } catch (e) {
      setErrors([actionErrorMessage(e)]);
    }
  };

  return (
    <ScrollView style={styles.page} contentContainerStyle={styles.content} keyboardShouldPersistTaps="handled">
      <FormErrors errors={errors} />
      <DateField label="Fecha de visita" value={fields.visitDate} onChange={set('visitDate')} />
      <DateField label="Próxima visita" value={fields.nextVisitDate} onChange={set('nextVisitDate')} />
      <TextField label="Veterinario" required value={fields.vetName} onChange={set('vetName')} />
      <TextField label="Diagnóstico" required value={fields.diagnosis} onChange={set('diagnosis')} />
      <TextField label="Tratamiento" required multiline value={fields.treatment} onChange={set('treatment')} />
      <TextField label="Notas" multiline value={fields.notes} onChange={set('notes')} />
      <PrimaryButton label="Guardar" busy={saving} onPress={save} />
      {isManager ? <DeleteButton onPress={remove} /> : null}
    </ScrollView>
  );
}

const styles = StyleSheet.create({
  page: { flex: 1, backgroundColor: colors.background },
  content: { padding: spacing.marginMobile, gap: spacing.sm },
  message: { margin: spacing.marginMobile },
});
