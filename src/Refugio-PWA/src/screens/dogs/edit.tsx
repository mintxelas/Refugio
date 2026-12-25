import { Stack, useRouter } from 'expo-router';
import { useState } from 'react';
import { Pressable, ScrollView, StyleSheet, Text } from 'react-native';
import { dogsApi } from '@shared/api/dogs';
import { actionErrorMessage } from '@shared/api/errors';
import { validateDogForm } from '@shared/dogForm';
import type { DogDto, DogPhotoDto, DogStatus } from '@shared/types';
import { useAuth } from '@/auth/auth-context';
import { FormErrors } from '@/components/fields';
import { form } from '@/components/form-styles';
import { Icon } from '@/components/icon';
import { Loading } from '@/components/loading';
import { PrimaryButton } from '@/components/primary-button';
import { confirm } from '@/confirm';
import { useLoad } from '@/hooks/use-load';
import { useSessionGuard } from '@/hooks/use-session-guard';
import { DogFields, StatusField, dogBody, type DogForm } from '@/screens/dogs/dog-fields';
import { Gallery } from '@/screens/dogs/gallery';
import { pickPhotos, type PhotoSource } from '@/screens/dogs/photo-picker';
import { colors, spacing, typography } from '@/theme';

type EditForm = DogForm & { status: DogStatus };

const formOf = (d: DogDto): EditForm => ({
  name: d.name, breed: d.breed, ageMonths: String(d.ageMonths), gender: d.gender, status: d.status,
  weightKg: String(d.weightKg), traits: d.traits ?? '', notes: d.notes ?? '', arrivalDate: d.arrivalDate.slice(0, 10),
});

export function DogEdit({ dogId }: { dogId: number }) {
  const { data, loading, failed } = useLoad(
    () => Promise.all([dogsApi.get(dogId), dogsApi.getPhotos(dogId)]), [dogId]);

  if (loading) return <Loading />;
  if (failed || !data) return <Text style={[form.error, styles.message]}>Error al cargar el perro.</Text>;
  return <EditView dog={data[0]} initialPhotos={data[1]} />;
}

function EditView({ dog, initialPhotos }: { dog: DogDto; initialPhotos: DogPhotoDto[] }) {
  const router = useRouter();
  const guard = useSessionGuard();
  const isManager = useAuth().user?.role === 'Manager';
  const [fields, setFields] = useState(formOf(dog));
  const [photos, setPhotos] = useState(initialPhotos);
  const [errors, setErrors] = useState<string[]>([]);
  const [saving, setSaving] = useState(false);

  const set = (field: keyof EditForm, value: string) => setFields(f => ({ ...f, [field]: value }));

  const save = async () => {
    const errs = validateDogForm(fields);
    setErrors(errs);
    if (errs.length) return;
    setSaving(true);
    try {
      await guard(dogsApi.update(dog.id, { ...dogBody(fields), status: fields.status }));
      router.dismissTo(`/dogs/${dog.id}`);
    } catch {
      setErrors(['Error al guardar los cambios.']);
      setSaving(false);
    }
  };

  const addPhotos = async (source: PhotoSource) => {
    const upload = await pickPhotos(source);
    if (!upload) return;
    try {
      await guard(dogsApi.uploadPhotos(dog.id, upload));
      setPhotos(await guard(dogsApi.getPhotos(dog.id)));
    } catch {
      setErrors(['Error al subir las fotos.']);
    }
  };

  const act = async (action: () => Promise<void>) => {
    try { await action(); } catch (e) { setErrors([actionErrorMessage(e)]); }
  };

  const makeDefault = (photoId: number) => act(async () => {
    await guard(dogsApi.setDefaultPhoto(photoId));
    setPhotos(ps => ps.map(p => ({ ...p, isDefault: p.id === photoId })));
  });

  const removePhoto = (photoId: number) => act(async () => {
    if (!(await confirm('¿Eliminar esta foto?'))) return;
    await guard(dogsApi.deletePhoto(photoId));
    setPhotos(ps => ps.filter(p => p.id !== photoId));
  });

  const removeDog = () => act(async () => {
    if (!(await confirm(`¿Eliminar a ${dog.name}? Puede deshacerse desde Admin.`))) return;
    await guard(dogsApi.delete(dog.id));
    router.dismissTo('/dogs');
  });

  return (
    <ScrollView style={styles.page} contentContainerStyle={styles.content} keyboardShouldPersistTaps="handled">
      <Stack.Screen options={{ title: `Editar ${dog.name}` }} />
      <FormErrors errors={errors} />
      <DogFields form={fields} set={set} />
      <StatusField value={fields.status} onChange={s => set('status', s)} />
      <PrimaryButton label="Guardar cambios" busy={saving} onPress={save} />
      <Gallery photos={photos} canRemove={isManager} onAdd={addPhotos} onMakeDefault={makeDefault} onRemove={removePhoto} />
      {isManager ? (
        <Pressable accessibilityRole="button" accessibilityLabel="Eliminar" style={styles.delete} onPress={removeDog}>
          <Icon name="delete" size={18} color={colors.error} />
          <Text style={styles.deleteLabel}>Eliminar</Text>
        </Pressable>
      ) : null}
    </ScrollView>
  );
}

const styles = StyleSheet.create({
  page: { flex: 1, backgroundColor: colors.background },
  content: { padding: spacing.marginMobile, gap: spacing.sm },
  message: { margin: spacing.marginMobile },
  delete: { flexDirection: 'row', alignItems: 'center', justifyContent: 'center', gap: spacing.xs, padding: spacing.sm },
  deleteLabel: { ...typography.labelMd, color: colors.error },
});
