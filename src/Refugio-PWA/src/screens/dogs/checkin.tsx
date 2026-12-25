import { useRouter } from 'expo-router';
import { useState } from 'react';
import { ScrollView, StyleSheet } from 'react-native';
import { dogsApi } from '@shared/api/dogs';
import { localDate } from '@shared/dates';
import { validateDogForm } from '@shared/dogForm';
import { FormErrors } from '@/components/fields';
import { PrimaryButton } from '@/components/primary-button';
import { useSessionGuard } from '@/hooks/use-session-guard';
import { DogFields, dogBody, type DogForm } from '@/screens/dogs/dog-fields';
import { colors, spacing } from '@/theme';

export function DogCheckin() {
  const router = useRouter();
  const guard = useSessionGuard();
  const today = localDate(new Date());
  const [fields, setFields] = useState<DogForm>({
    name: '', breed: '', ageMonths: '', gender: 'Male', weightKg: '', traits: '', notes: '', arrivalDate: today,
  });
  const [errors, setErrors] = useState<string[]>([]);
  const [saving, setSaving] = useState(false);

  const set = (field: keyof DogForm, value: string) => setFields(f => ({ ...f, [field]: value }));

  const submit = async () => {
    const errs = validateDogForm(fields);
    setErrors(errs);
    if (errs.length) return;
    setSaving(true);
    try {
      const dog = await guard(dogsApi.create(dogBody(fields)));
      router.replace(`/dogs/${dog.id}`);
    } catch {
      setErrors(['Error al registrar el perro. Inténtalo de nuevo.']);
      setSaving(false);
    }
  };

  return (
    <ScrollView style={styles.page} contentContainerStyle={styles.content} keyboardShouldPersistTaps="handled">
      <FormErrors errors={errors} />
      <DogFields form={fields} set={set} maxArrival={today} />
      <PrimaryButton label="Registrar" busy={saving} onPress={submit} />
    </ScrollView>
  );
}

const styles = StyleSheet.create({
  page: { flex: 1, backgroundColor: colors.background },
  content: { padding: spacing.marginMobile, gap: spacing.sm },
});
