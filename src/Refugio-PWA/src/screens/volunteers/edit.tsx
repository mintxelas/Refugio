import { useRouter } from 'expo-router';
import { useState } from 'react';
import { StyleSheet, Text } from 'react-native';
import { actionErrorMessage } from '@shared/api/errors';
import { volunteersApi } from '@shared/api/volunteers';
import { ROLE_LABELS, VOLUNTEER_STATUS_LABELS } from '@shared/labels';
import type { VolunteerDto, VolunteerStatus } from '@shared/types';
import { DeleteButton } from '@/components/delete-button';
import { EditPage } from '@/components/edit-page';
import { ChoiceField, TextField } from '@/components/fields';
import { form } from '@/components/form-styles';
import { Loading } from '@/components/loading';
import { SwitchField } from '@/components/switch-field';
import { confirm } from '@/confirm';
import { useLoad } from '@/hooks/use-load';
import { useSessionGuard } from '@/hooks/use-session-guard';
import { colors, spacing, typography } from '@/theme';

const roles = Object.entries(ROLE_LABELS).map(([value, label]) => ({ value, label }));
const statuses = (Object.keys(VOLUNTEER_STATUS_LABELS) as VolunteerStatus[]).map(value => ({ value, label: VOLUNTEER_STATUS_LABELS[value] }));

const formOf = (v: VolunteerDto | null) => ({
  name: v?.name ?? '', email: v?.email ?? '', phone: v?.phone ?? '', role: v?.role ?? 'Volunteer',
  status: v?.status ?? ('Active' as VolunteerStatus), notes: v?.notes ?? '', canLogin: v?.canLogin ?? false,
  newPassword: '', preferredLanguage: v?.preferredLanguage ?? '',
});
type VolunteerForm = ReturnType<typeof formOf>;

/** A new volunteer (no id) or an existing one. Manager only (see the layout). */
export function VolunteerEdit({ volunteerId }: { volunteerId: number | null }) {
  const { data, loading, failed } = useLoad(
    () => (volunteerId ? volunteersApi.get(volunteerId) : Promise.resolve(null)), [volunteerId]);

  if (loading) return <Loading />;
  if (failed) return <Text style={[form.error, styles.message]}>Voluntario no encontrado.</Text>;
  return <EditView volunteerId={volunteerId} initial={formOf(data)} />;
}

const orNull = (text: string) => text.trim() || null;

function EditView({ volunteerId, initial }: { volunteerId: number | null; initial: VolunteerForm }) {
  const router = useRouter();
  const guard = useSessionGuard();
  const [fields, setFields] = useState(initial);
  const [errors, setErrors] = useState<string[]>([]);
  const [saving, setSaving] = useState(false);
  const set = <K extends keyof VolunteerForm>(field: K) => (value: VolunteerForm[K]) => setFields(f => ({ ...f, [field]: value }));

  const save = async () => {
    const errs: string[] = [];
    if (!fields.name.trim()) errs.push('El nombre es obligatorio.');
    if (!fields.email.trim()) errs.push('El email es obligatorio.');
    setErrors(errs);
    if (errs.length) return;
    setSaving(true);
    const common = {
      name: fields.name.trim(), email: fields.email.trim(), phone: orNull(fields.phone), role: fields.role,
      notes: orNull(fields.notes), canLogin: fields.canLogin,
    };
    try {
      await guard(volunteerId
        ? volunteersApi.update(volunteerId, {
          ...common, status: fields.status, newPassword: orNull(fields.newPassword), preferredLanguage: orNull(fields.preferredLanguage),
        })
        : volunteersApi.create({ ...common, password: orNull(fields.newPassword), preferredLanguage: orNull(fields.preferredLanguage) }));
      router.dismissTo('/volunteers');
    } catch {
      setErrors(['Error al guardar.']);
      setSaving(false);
    }
  };

  const remove = async (id: number) => {
    if (!(await confirm('¿Eliminar este voluntario?'))) return;
    try {
      await guard(volunteersApi.delete(id));
      router.dismissTo('/volunteers');
    } catch (e) {
      setErrors([actionErrorMessage(e)]);
    }
  };

  return (
    <EditPage errors={errors} saving={saving} onSave={save}
      after={volunteerId ? <DeleteButton onPress={() => remove(volunteerId)} /> : null}>
      <TextField label="Nombre" required value={fields.name} onChange={set('name')} />
      <TextField label="Email" required value={fields.email} onChange={set('email')} inputMode="email" autoCapitalize="none" />
      <TextField label="Teléfono" value={fields.phone} onChange={set('phone')} inputMode="tel" />
      <ChoiceField label="Rol" value={fields.role} choices={roles} onChange={set('role')} />
      {volunteerId ? <ChoiceField label="Estado" value={fields.status} choices={statuses} onChange={set('status')} /> : null}
      <TextField label="Notas" multiline value={fields.notes} onChange={set('notes')} />
      <Text style={styles.section}>Acceso al sistema</Text>
      <SwitchField label="Puede iniciar sesión" value={fields.canLogin} onChange={set('canLogin')} />
      {fields.canLogin ? (
        <TextField label={volunteerId ? 'Nueva contraseña (dejar en blanco para mantener la actual)' : 'Contraseña'}
          value={fields.newPassword} onChange={set('newPassword')} secureTextEntry autoCapitalize="none" placeholder="••••••••" />
      ) : null}
    </EditPage>
  );
}

const styles = StyleSheet.create({
  message: { margin: spacing.marginMobile },
  section: { ...typography.labelMd, color: colors.onSurface, marginTop: spacing.sm },
});
