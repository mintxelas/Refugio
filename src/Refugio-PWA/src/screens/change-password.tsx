import { useState } from 'react';
import { ActivityIndicator, Pressable, ScrollView, StyleSheet, Text, TextInput } from 'react-native';
import { authApi } from '@shared/api/auth';
import { ApiError } from '@shared/api/client';
import { form } from '@/components/form-styles';
import { colors, spacing } from '@/theme';

const empty = { current: '', newPw: '', confirm: '' };

/** The web's rules, messages and calls (ClientApp/src/pages/ChangePassword.tsx). */
function validate(f: typeof empty): string[] {
  const errs: string[] = [];
  if (!f.current.trim()) errs.push('La contraseña actual es obligatoria.');
  if (f.newPw.length < 6) errs.push('La nueva contraseña debe tener al menos 6 caracteres.');
  if (f.newPw !== f.confirm) errs.push('Las contraseñas no coinciden.');
  return errs;
}

export function ChangePassword() {
  const [fields, setFields] = useState(empty);
  const [errors, setErrors] = useState<string[]>([]);
  const [saving, setSaving] = useState(false);
  const [success, setSuccess] = useState(false);

  const set = (field: keyof typeof empty) => (value: string) => setFields(prev => ({ ...prev, [field]: value }));

  const submit = async () => {
    setSuccess(false);
    const errs = validate(fields);
    setErrors(errs);
    if (errs.length) return;
    setSaving(true);
    try {
      await authApi.changePassword(fields.current, fields.newPw, fields.confirm);
      setSuccess(true);
      setFields(empty);
    } catch (err) {
      setErrors([err instanceof ApiError && err.status === 400
        ? 'La contraseña actual es incorrecta.'
        : 'Error al cambiar la contraseña.']);
    } finally {
      setSaving(false);
    }
  };

  return (
    <ScrollView style={styles.page} contentContainerStyle={styles.content}>
      {errors.map(e => <Text key={e} style={form.error}>{e}</Text>)}
      {success ? <Text style={form.success}>Contraseña cambiada correctamente.</Text> : null}
      <Field label="Contraseña actual" value={fields.current} onChange={set('current')} autoComplete="current-password" />
      <Field label="Nueva contraseña" value={fields.newPw} onChange={set('newPw')} autoComplete="new-password" />
      <Field label="Confirmar nueva contraseña" value={fields.confirm} onChange={set('confirm')} autoComplete="new-password" />
      <Pressable style={[form.button, saving && form.busy]} onPress={submit} disabled={saving} accessibilityRole="button">
        {saving ? <ActivityIndicator color={colors.onPrimary} /> : null}
        <Text style={form.buttonText}>Actualizar contraseña</Text>
      </Pressable>
    </ScrollView>
  );
}

interface FieldProps {
  label: string;
  value: string;
  onChange: (value: string) => void;
  autoComplete: 'current-password' | 'new-password';
}

function Field({ label, value, onChange, autoComplete }: FieldProps) {
  return (
    <>
      <Text style={form.label}>{label}</Text>
      <TextInput
        accessibilityLabel={label}
        style={form.input}
        value={value}
        onChangeText={onChange}
        secureTextEntry
        autoComplete={autoComplete}
      />
    </>
  );
}

const styles = StyleSheet.create({
  page: { flex: 1, backgroundColor: colors.background },
  content: { padding: spacing.marginMobile, gap: spacing.base },
});
