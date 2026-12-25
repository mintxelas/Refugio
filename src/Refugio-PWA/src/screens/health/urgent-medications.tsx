import { ScrollView, StyleSheet, Text } from 'react-native';
import { dashboardApi } from '@shared/api/dashboard';
import type { UrgentMedicationDto } from '@shared/types';
import { Card } from '@/components/card';
import { form } from '@/components/form-styles';
import { ListRow } from '@/components/list-row';
import { Loading } from '@/components/loading';
import { shortDate } from '@/dates';
import { useLoad } from '@/hooks/use-load';
import { colors, spacing, typography } from '@/theme';

const details = (m: UrgentMedicationDto) =>
  [m.dosage, m.frequency, m.endDate && `Finaliza el ${shortDate(m.endDate)}`].filter(Boolean).join(' · ');

export function UrgentMedications() {
  const { data, loading, failed } = useLoad(() => dashboardApi.getUrgentMedications(), []);

  if (loading) return <Loading />;
  const meds = data ?? [];

  return (
    <ScrollView style={styles.page} contentContainerStyle={styles.content}>
      <Text style={styles.lead}>Perros con medicación activa que finaliza en los próximos 3 días.</Text>
      {failed ? <Text style={form.error}>Error al cargar los medicamentos urgentes.</Text> : null}
      {meds.length === 0 ? <Text style={styles.empty}>No hay medicamentos urgentes.</Text> : (
        <Card>
          {meds.map(m => (
            <ListRow key={m.medicationId} icon="medication" iconColor={colors.error} title={`${m.dogName} — ${m.name}`}
              subtitle={details(m)} href={`/dogs/${m.dogId}/medications/${m.medicationId}`} />
          ))}
        </Card>
      )}
    </ScrollView>
  );
}

const styles = StyleSheet.create({
  page: { flex: 1, backgroundColor: colors.background },
  content: { padding: spacing.marginMobile, gap: spacing.sm },
  lead: { ...typography.bodyMd, color: colors.onSurfaceVariant },
  empty: { ...typography.bodySm, color: colors.onSurfaceVariant, textAlign: 'center', paddingVertical: spacing.md },
});
