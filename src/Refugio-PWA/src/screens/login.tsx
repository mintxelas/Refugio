import { useState } from 'react';
import { ActivityIndicator, Pressable, StyleSheet, Text, TextInput, View } from 'react-native';
import { useAuth } from '@/auth/auth-context';
import { form } from '@/components/form-styles';
import { colors, spacing, typography } from '@/theme';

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

      <View style={form.card}>
        <Text style={styles.title}>Iniciar sesión</Text>
        {error ? <Text style={form.error}>{error}</Text> : null}

        <Text style={form.label}>Correo electrónico</Text>
        <TextInput
          accessibilityLabel="Correo electrónico"
          style={form.input}
          value={email}
          onChangeText={setEmail}
          inputMode="email"
          autoCapitalize="none"
          autoComplete="email"
          placeholder="you@example.com"
        />

        <Text style={form.label}>Contraseña</Text>
        <TextInput
          accessibilityLabel="Contraseña"
          style={form.input}
          value={password}
          onChangeText={setPassword}
          secureTextEntry
          autoComplete="current-password"
          onSubmitEditing={submit}
        />

        <Pressable style={[form.button, busy && form.busy]} onPress={submit} disabled={busy} accessibilityRole="button">
          {busy ? <ActivityIndicator color={colors.onPrimary} /> : null}
          <Text style={form.buttonText}>Entrar</Text>
        </Pressable>
      </View>
    </View>
  );
}

const styles = StyleSheet.create({
  page: { flex: 1, justifyContent: 'center', padding: spacing.marginMobile, backgroundColor: colors.background },
  brand: { ...typography.headlineXl, color: colors.primary, textAlign: 'center' },
  tagline: { ...typography.bodySm, color: colors.onSurfaceVariant, textAlign: 'center', marginBottom: spacing.lg },
  title: { ...typography.headlineMd, color: colors.onSurface, marginBottom: spacing.base },
});
