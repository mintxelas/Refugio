import { Stack, useRouter } from 'expo-router';
import { Pressable, ScrollView, StyleSheet, Text, View } from 'react-native';
import { dogsApi } from '@shared/api/dogs';
import type { DogDto, DogPhotoDto } from '@shared/types';
import { Card } from '@/components/card';
import { DogPhoto } from '@/components/dog-photo';
import { form } from '@/components/form-styles';
import { Icon } from '@/components/icon';
import { Loading } from '@/components/loading';
import { DogStatusChip } from '@/components/status-chip';
import { TextButton } from '@/components/text-button';
import { shortDate } from '@/dates';
import { useLoad } from '@/hooks/use-load';
import { ageLabel, genderLabel } from '@/screens/dogs/dog-facts';
import { colors, radius, spacing, typography } from '@/theme';

export function DogDetail({ dogId }: { dogId: number }) {
  const { data, loading, failed } = useLoad(
    () => Promise.all([dogsApi.get(dogId), dogsApi.getPhotos(dogId)]), [dogId]);

  if (loading) return <Loading />;
  if (failed || !data) return <Text style={[form.error, styles.message]}>Perro no encontrado.</Text>;
  const [dog, photos] = data;
  return <DogView dog={dog} photos={photos} />;
}

function DogView({ dog, photos }: { dog: DogDto; photos: DogPhotoDto[] }) {
  const router = useRouter();
  const mainPhoto = photos.find(p => p.isDefault) ?? photos[0];
  const addHealth = () => router.push(`/health?dogId=${dog.id}`);

  return (
    <ScrollView style={styles.page} contentContainerStyle={styles.content}>
      <Stack.Screen options={{ title: dog.name }} />
      <Card>
        <View style={styles.photo}>
          <DogPhoto url={mainPhoto?.url ?? null} size={240} />
        </View>
        <View style={styles.nameRow}>
          <Text style={styles.name}>{dog.name}</Text>
          <DogStatusChip status={dog.status} />
        </View>
        <Text style={styles.breed}>{dog.breed}</Text>
        <View style={styles.facts}>
          <Fact label="Edad" value={ageLabel(dog.ageMonths)} />
          <Fact label="Sexo" value={genderLabel(dog.gender)} />
          <Fact label="Peso" value={`${dog.weightKg}kg`} />
          <Fact label="Llegada" value={shortDate(dog.arrivalDate)} />
        </View>
        {dog.traits ? <Fact label="Características" value={dog.traits} /> : null}
        {dog.notes ? <Fact label="Notas" value={dog.notes} /> : null}
        <Pressable accessibilityRole="button" accessibilityLabel="Editar" style={form.button}
          onPress={() => router.push(`/dogs/${dog.id}/edit`)}>
          <Icon name="edit" color={colors.onPrimary} size={20} />
          <Text style={form.buttonText}>Editar</Text>
        </Pressable>
      </Card>

      {photos.length > 1 ? (
        <Card title="Fotos">
          <View style={styles.gallery}>
            {photos.map(p => (
              <View key={p.id} style={p.isDefault && styles.defaultPhoto}>
                <DogPhoto url={p.url} size={80} />
              </View>
            ))}
          </View>
        </Card>
      ) : null}

      <Card title="Registros médicos" action={<TextButton icon="add" label="Añadir" onPress={addHealth} />}>
        {(dog.medicalRecords ?? []).length === 0
          ? <Text style={styles.empty}>Sin registros médicos.</Text>
          : dog.medicalRecords!.map(r => (
            <Row key={r.id} icon="medical_services" title={r.diagnosis} subtitle={`${r.vetName} · ${shortDate(r.visitDate)}`} />
          ))}
      </Card>

      <Card title="Medicamentos" action={<TextButton icon="add" label="Añadir" onPress={addHealth} />}>
        {(dog.medications ?? []).length === 0
          ? <Text style={styles.empty}>Sin medicamentos.</Text>
          : dog.medications!.map(m => (
            <Row key={m.id} icon="medication" active={m.isActive} title={`${m.name} — ${m.dosage}`}
              subtitle={`${m.frequency} · ${m.isActive ? 'Activo' : 'Inactivo'}`} />
          ))}
      </Card>
    </ScrollView>
  );
}

function Fact({ label, value }: { label: string; value: string }) {
  return (
    <View style={styles.fact}>
      <Text style={styles.factLabel}>{label}</Text>
      <Text style={styles.factValue}>{value}</Text>
    </View>
  );
}

function Row({ icon, title, subtitle, active }: { icon: string; title: string; subtitle: string; active?: boolean }) {
  return (
    <View style={styles.row}>
      <Icon name={icon} size={18} color={active ? colors.primary : colors.onSurfaceVariant} />
      <View style={styles.rowText}>
        <Text style={styles.rowTitle}>{title}</Text>
        <Text style={styles.rowSubtitle}>{subtitle}</Text>
      </View>
    </View>
  );
}

const styles = StyleSheet.create({
  page: { flex: 1, backgroundColor: colors.background },
  content: { padding: spacing.marginMobile, gap: spacing.sm },
  message: { margin: spacing.marginMobile },
  photo: { alignItems: 'center' },
  nameRow: { flexDirection: 'row', alignItems: 'center', justifyContent: 'space-between', gap: spacing.xs },
  name: { ...typography.headlineMd, color: colors.onSurface, flexShrink: 1 },
  breed: { ...typography.bodyMd, color: colors.onSurfaceVariant },
  facts: { flexDirection: 'row', flexWrap: 'wrap', rowGap: spacing.base },
  fact: { width: '50%' },
  factLabel: { ...typography.labelSm, color: colors.onSurfaceVariant },
  factValue: { ...typography.bodySm, color: colors.onSurface },
  gallery: { flexDirection: 'row', flexWrap: 'wrap', gap: spacing.base },
  defaultPhoto: { borderWidth: 2, borderColor: colors.primary, borderRadius: radius.lg + 2 },
  empty: { ...typography.bodySm, color: colors.onSurfaceVariant },
  row: { flexDirection: 'row', gap: spacing.sm, paddingVertical: spacing.xs },
  rowText: { flex: 1 },
  rowTitle: { ...typography.bodySm, color: colors.onSurface },
  rowSubtitle: { ...typography.labelSm, color: colors.onSurfaceVariant },
});
