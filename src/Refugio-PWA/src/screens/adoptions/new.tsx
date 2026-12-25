import { useRouter } from 'expo-router';
import { useState } from 'react';
import { ScrollView, StyleSheet } from 'react-native';
import { adoptionsApi } from '@shared/api/adoptions';
import { dogsApi } from '@shared/api/dogs';
import { FormErrors, TextField } from '@/components/fields';
import { Loading } from '@/components/loading';
import { PrimaryButton } from '@/components/primary-button';
import { SelectField } from '@/components/select-field';
import { useLoad } from '@/hooks/use-load';
import { useSessionGuard } from '@/hooks/use-session-guard';
import { ApplicantFields, applicantBody, applicantErrors, type Applicant } from '@/screens/adoptions/applicant-fields';
import { colors, spacing } from '@/theme';

type NewForm = Applicant & { notes: string };

export function NewAdoption() {
  const router = useRouter();
  const guard = useSessionGuard();
  const { data: dogs, loading } = useLoad(() => dogsApi.list(), []);
  const [dogId, setDogId] = useState<number | null>(null);
  const [fields, setFields] = useState<NewForm>({ applicantName: '', applicantEmail: '', applicantPhone: '', type: 'Adoption', notes: '' });
  const [errors, setErrors] = useState<string[]>([]);
  const [saving, setSaving] = useState(false);
  const set = <K extends keyof NewForm>(field: K, value: NewForm[K]) => setFields(f => ({ ...f, [field]: value }));

  if (loading) return <Loading />;
  const candidates = (dogs ?? []).filter(d => d.status === 'Available' || d.status === 'Foster');

  const send = async () => {
    const errs = [...(dogId ? [] : ['Selecciona un perro.']), ...applicantErrors(fields)];
    setErrors(errs);
    if (errs.length || !dogId) return;
    setSaving(true);
    try {
      await guard(adoptionsApi.create({ dogId, ...applicantBody(fields), notes: fields.notes.trim() || null }));
      router.dismissTo('/adoptions');
    } catch {
      setErrors(['Error al enviar la solicitud.']);
      setSaving(false);
    }
  };

  return (
    <ScrollView style={styles.page} contentContainerStyle={styles.content} keyboardShouldPersistTaps="handled">
      <FormErrors errors={errors} />
      <SelectField label="Perro" placeholder="Seleccionar perro" value={dogId}
        options={candidates.map(d => ({ value: d.id, label: d.name }))} onChange={setDogId} />
      <ApplicantFields form={fields} onChange={changes => setFields(f => ({ ...f, ...changes }))} />
      <TextField label="Notas" value={fields.notes} onChange={v => set('notes', v)} />
      <PrimaryButton label="Enviar" busy={saving} onPress={send} />
    </ScrollView>
  );
}

const styles = StyleSheet.create({
  page: { flex: 1, backgroundColor: colors.background },
  content: { padding: spacing.marginMobile, gap: spacing.sm },
});
