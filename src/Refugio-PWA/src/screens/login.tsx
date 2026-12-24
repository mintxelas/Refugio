import { useState } from 'react';
import { ActivityIndicator, Pressable, StyleSheet, Text, TextInput, View } from 'react-native';
import { useAuth } from '@/auth/auth-context';
import { colors, radius, spacing, typography } from '@/theme';

export function Login() {
  const { login } = useAuth();
  const [email, setEmail] = useState('');
  const [password, setPassword] = useState('');
  const [error, setError] = useState('');
  const [busy, setBusy] = useState(false);

  const submit = async () => {
    setError('');
    setBusy(true);
    try {
      if (!(await login(email, password))) setError('Email o contraseña incorrectos.');
    } catch {
      setError('Ha ocurrido un error inesperado. Inténtalo de nuevo.');
    } finally {
      setBusy(false);
    }
  };

  return (
    <View style={styles.page}>
      <Text style={styles.brand}>Refugio</Text>
      <Text style={styles.tagline}>Gestión del refugio</Text>

      <View style={styles.card}>
        <Text style={styles.title}>Iniciar sesión</Text>
        {error ? <Text style={styles.error}>{error}</Text> : null}

        <Text style={styles.label}>Correo electrónico</Text>
        <TextInput
          accessibilityLabel="Correo electrónico"
          style={styles.input}
          value={email}
          onChangeText={setEmail}
          inputMode="email"
          autoCapitalize="none"
          autoComplete="email"
          placeholder="you@example.com"
        />

        <Text style={styles.label}>Contraseña</Text>
        <TextInput
          accessibilityLabel="Contraseña"
          style={styles.input}
          value={password}
          onChangeText={setPassword}
          secureTextEntry
          autoComplete="current-password"
          onSubmitEditing={submit}
        />

        <Pressable style={[styles.button, busy && styles.busy]} onPress={submit} disabled={busy} accessibilityRole="button">
          {busy ? <ActivityIndicator color={colors.onPrimary} /> : null}
          <Text style={styles.buttonText}>Entrar</Text>
        </Pressable>
      </View>
    </View>
  );
}

const styles = StyleSheet.create({
  page: { flex: 1, justifyContent: 'center', padding: spacing.marginMobile, backgroundColor: colors.background },
  brand: { ...typography.headlineXl, color: colors.primary, textAlign: 'center' },
  tagline: { ...typography.bodySm, color: colors.onSurfaceVariant, textAlign: 'center', marginBottom: spacing.lg },
  card: {
    backgroundColor: colors.surfaceContainerLowest, borderRadius: radius.xl, borderWidth: 1,
    borderColor: colors.outlineVariant, padding: spacing.md, gap: spacing.base,
  },
  title: { ...typography.headlineMd, color: colors.onSurface, marginBottom: spacing.base },
  error: {
    ...typography.bodySm, color: colors.onErrorContainer, backgroundColor: colors.errorContainer,
    borderRadius: radius.lg, padding: spacing.sm,
  },
  label: { ...typography.labelMd, color: colors.onSurface },
  input: {
    ...typography.bodyMd, color: colors.onSurface, backgroundColor: colors.surfaceContainer,
    borderWidth: 1, borderColor: colors.outlineVariant, borderRadius: radius.lg, padding: spacing.sm,
  },
  button: {
    flexDirection: 'row', justifyContent: 'center', alignItems: 'center', gap: spacing.base,
    backgroundColor: colors.primary, borderRadius: radius.lg, padding: spacing.sm, marginTop: spacing.base,
  },
  busy: { opacity: 0.6 },
  buttonText: { ...typography.labelMd, color: colors.onPrimary },
});
