import { useEffect, useState } from 'react';
import { Image, Linking, ScrollView, StyleSheet, Text, View } from 'react-native';
import { settingsApi } from '@shared/api/settings';
import type { ShelterSettingsDto } from '@shared/types';
import { Card } from '@/components/card';
import { FormErrors, TextField } from '@/components/fields';
import { form } from '@/components/form-styles';
import { Icon } from '@/components/icon';
import { Loading } from '@/components/loading';
import { PrimaryButton } from '@/components/primary-button';
import { useLoad } from '@/hooks/use-load';
import { useSessionGuard } from '@/hooks/use-session-guard';
import { pickLogo } from '@/photo-picker';
import { colors, radius, spacing, typography } from '@/theme';

const logoError = 'Error al subir el logotipo. Solo PNG, máximo 5 MB.';

/** The web's Configuración: name and phrase, the logo (a PNG from the gallery) and the backup. Manager only. */
export function Settings() {
  const { data, loading, failed } = useLoad(() => settingsApi.get(), []);
  if (loading) return <Loading />;
  if (failed || !data) return <Text style={[form.error, styles.message]}>Error al cargar la configuración.</Text>;
  return <SettingsView initial={data} />;
}

function SettingsView({ initial }: { initial: ShelterSettingsDto }) {
  const guard = useSessionGuard();
  const [settings, setSettings] = useState(initial);
  const [name, setName] = useState(initial.name);
  const [phrase, setPhrase] = useState(initial.phrase ?? '');
  const [errors, setErrors] = useState<string[]>([]);
  const [saving, setSaving] = useState(false);
  const [saved, setSaved] = useState(false);

  useEffect(() => {
    if (!saved) return;
    const timer = setTimeout(() => setSaved(false), 3000);
    return () => clearTimeout(timer);
  }, [saved]);

  const save = async () => {
    if (!name.trim()) { setErrors(['El nombre del refugio es obligatorio.']); return; }
    setSaving(true);
    setErrors([]);
    try {
      setSettings(await guard(settingsApi.update(name.trim(), phrase.trim() || null)));
      setSaved(true);
    } catch {
      setErrors(['Error al guardar la configuración.']);
    } finally {
      setSaving(false);
    }
  };

  const uploadLogo = async () => {
    const upload = await pickLogo();
    if (!upload) return;
    if (upload === 'not-png') { setErrors([logoError]); return; }
    try {
      const { url } = await guard(settingsApi.uploadLogo(upload));
      setSettings(s => ({ ...s, logoUrl: url }));
    } catch {
      setErrors([logoError]);
    }
  };

  return (
    <ScrollView style={styles.page} contentContainerStyle={styles.content} keyboardShouldPersistTaps="handled">
      <Card>
        <FormErrors errors={errors} />
        {saved ? <Text style={styles.saved}>Configuración guardada correctamente.</Text> : null}
        <TextField label="Nombre del refugio" required value={name} onChange={setName} placeholder="Haven Sanctuary" />
        <TextField label="Lema / Frase" value={phrase} onChange={setPhrase} placeholder="Donde cada cola encuentra un hogar" />
        <PrimaryButton label="Guardar configuración" busy={saving} onPress={save} />
      </Card>
      <Card title="Logotipo del refugio">
        <View style={styles.logoRow}>
          <View style={styles.logo}>
            {settings.logoUrl
              ? <Image source={{ uri: settings.logoUrl }} style={StyleSheet.absoluteFill} accessibilityLabel="logo" />
              : <Icon name="pets" size={40} color={colors.onPrimaryFixed} />}
          </View>
          <Text style={styles.hint}>Formato PNG, máximo 5 MB. Se redimensionará a 100×100.</Text>
        </View>
        <PrimaryButton label="Subir logotipo" icon="upload" onPress={uploadLogo} />
      </Card>
      <Card title="Copia de seguridad">
        <Text style={styles.hint}>Descarga un archivo ZIP con la base de datos y todas las fotos subidas.</Text>
        <PrimaryButton label="Descargar copia de seguridad" icon="download" onPress={() => Linking.openURL('/api/settings/backup')} />
      </Card>
    </ScrollView>
  );
}

const styles = StyleSheet.create({
  page: { flex: 1, backgroundColor: colors.background },
  content: { padding: spacing.marginMobile, gap: spacing.sm },
  message: { margin: spacing.marginMobile },
  saved: {
    ...typography.bodySm, color: colors.primary, backgroundColor: colors.surfaceContainerLow, borderRadius: radius.lg,
    padding: spacing.sm, borderWidth: 1, borderColor: colors.primaryFixedDim,
  },
  logoRow: { flexDirection: 'row', alignItems: 'center', gap: spacing.sm },
  logo: {
    width: 96, height: 96, borderRadius: radius.xl, overflow: 'hidden', backgroundColor: colors.primaryFixed,
    alignItems: 'center', justifyContent: 'center',
  },
  hint: { ...typography.bodySm, color: colors.onSurfaceVariant, flex: 1 },
});
