import { useLocalSearchParams, useRouter } from 'expo-router';
import { ScrollView, StyleSheet, Text, View } from 'react-native';
import { dashboardApi } from '@shared/api/dashboard';
import { dogsApi } from '@shared/api/dogs';
import type { MedicalRecordDto, MedicationDto, UpcomingVisit } from '@shared/types';
import { Card } from '@/components/card';
import { form } from '@/components/form-styles';
import { Loading } from '@/components/loading';
import { SelectField } from '@/components/select-field';
import { shortDate } from '@/dates';
import { useLoad } from '@/hooks/use-load';
import { AddMedicalRecord } from '@/screens/health/add-medical-record';
import { AddMedication } from '@/screens/health/add-medication';
import { colors, radius, spacing, typography } from '@/theme';

/** The web's Panel de salud: upcoming vet visits, a dog picker and the two add forms for that dog. */
export function Health() {
  const router = useRouter();
  const { dogId } = useLocalSearchParams<{ dogId?: string }>();
  const selected = dogId ? Number(dogId) : null;
  const { data, loading, failed } = useLoad(
    () => Promise.all([dogsApi.list(), dashboardApi.getUpcomingVisits().catch((): UpcomingVisit[] => [])]), []);

  if (loading) return <Loading />;
  const [dogs, visits] = data ?? [[], []];

  return (
    <ScrollView style={styles.page} contentContainerStyle={styles.content} keyboardShouldPersistTaps="handled">
      {failed ? <Text style={form.error}>Error al cargar datos de salud.</Text> : null}
      {visits.length > 0 ? <UpcomingVisits visits={visits} /> : null}
      <Card>
        <SelectField label="Seleccionar perro" placeholder="-- Seleccionar perro --" value={selected}
          options={dogs.map(d => ({ value: d.id, label: `${d.name} (${d.breed})` }))}
          onChange={id => router.setParams({ dogId: String(id) })} />
      </Card>
      {selected ? <DogHealth dogId={selected} /> : null}
    </ScrollView>
  );
}

function UpcomingVisits({ visits }: { visits: UpcomingVisit[] }) {
  return (
    <Card title="Próximas visitas al veterinario">
      {visits.map((v, i) => (
        <View key={i} style={styles.visit}>
          <Text style={styles.visitDog}>{v.dogName}</Text>
          <Text style={styles.muted}>{v.vetName}</Text>
          <Text style={styles.visitDate}>{shortDate(v.nextVisitDate)}</Text>
          <Text style={styles.muted}>{v.diagnosis}</Text>
        </View>
      ))}
    </Card>
  );
}

function DogHealth({ dogId }: { dogId: number }) {
  const { data, setData, loading } = useLoad(
    () => Promise.all([dogsApi.getMedicalRecords(dogId), dogsApi.getMedications(dogId)]), [dogId]);

  if (loading || !data) return <Loading />;
  const [records, medications] = data;
  const addRecord = (r: MedicalRecordDto) => setData([[r, ...records], medications]);
  const addMedication = (m: MedicationDto) => setData([records, [m, ...medications]]);

  return (
    <>
      <AddMedicalRecord dogId={dogId} records={records} added={addRecord} />
      <AddMedication dogId={dogId} medications={medications} added={addMedication} />
    </>
  );
}

const styles = StyleSheet.create({
  page: { flex: 1, backgroundColor: colors.background },
  content: { padding: spacing.marginMobile, gap: spacing.sm },
  visit: { backgroundColor: colors.surfaceContainer, borderRadius: radius.lg, padding: spacing.sm },
  visitDog: { ...typography.labelMd, color: colors.onSurface },
  visitDate: { ...typography.bodySm, color: colors.primary },
  muted: { ...typography.bodySm, color: colors.onSurfaceVariant },
});
