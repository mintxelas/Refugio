import { useLocalSearchParams, useRouter } from 'expo-router';
import { Pressable, ScrollView, StyleSheet, Text, View } from 'react-native';
import { dashboardApi } from '@shared/api/dashboard';
import type { ShelterStayStats } from '@shared/types';
import { Card } from '@/components/card';
import { form } from '@/components/form-styles';
import { Icon } from '@/components/icon';
import { Loading } from '@/components/loading';
import { useLoad } from '@/hooks/use-load';
import { Conversion } from '@/screens/reports/conversion';
import { colors, spacing, typography } from '@/theme';

/** The web's Informes: the year (in the URL as ?year=, this year by default), its adoption conversion and the stay by breed. */
export function Reports() {
  const router = useRouter();
  const params = useLocalSearchParams<{ year?: string }>();
  const year = Number(params.year ?? new Date().getFullYear());
  const { data, loading, failed } = useLoad(
    () => Promise.all([dashboardApi.getAdoptionConversion(year), dashboardApi.getShelterStay()]), [year]);
  const setYear = (y: number) => router.setParams({ year: String(y) });

  return (
    <ScrollView style={styles.page} contentContainerStyle={styles.content}>
      <View style={styles.nav}>
        <Arrow icon="chevron_left" label="Año anterior" onPress={() => setYear(year - 1)} />
        <Text style={styles.year}>{year}</Text>
        <Arrow icon="chevron_right" label="Año siguiente" onPress={() => setYear(year + 1)} />
      </View>
      {loading ? <Loading /> : failed || !data ? <Text style={form.error}>Error al cargar los datos.</Text> : (
        <>
          <Conversion year={year} stats={data[0]} />
          {data[1].byBreed.length > 0 ? <Stay stats={data[1]} /> : null}
        </>
      )}
    </ScrollView>
  );
}

function Stay({ stats }: { stats: ShelterStayStats }) {
  const breeds = [...stats.byBreed].sort((a, b) => b.avgDays - a.avgDays);
  return (
    <Card title="Estancia media en el refugio por raza">
      <View style={[styles.row, styles.head]}>
        {['Raza', 'Días medios', 'Perros'].map(h => <Text key={h} style={[styles.cell, styles.headText]}>{h}</Text>)}
      </View>
      {breeds.map(b => (
        <View key={b.breed} style={styles.row} testID="breed-row">
          <Text style={styles.cell}>{b.breed}</Text>
          <Text style={[styles.cell, styles.days]}>{b.avgDays.toFixed(1)}</Text>
          <Text style={[styles.cell, styles.muted]}>{b.count}</Text>
        </View>
      ))}
    </Card>
  );
}

function Arrow({ icon, label, onPress }: { icon: string; label: string; onPress: () => void }) {
  return (
    <Pressable accessibilityRole="button" accessibilityLabel={label} onPress={onPress} style={styles.arrow} hitSlop={8}>
      <Icon name={icon} color={colors.onSurface} />
    </Pressable>
  );
}

const styles = StyleSheet.create({
  page: { flex: 1, backgroundColor: colors.background },
  content: { padding: spacing.marginMobile, gap: spacing.sm },
  nav: { flexDirection: 'row', alignItems: 'center', justifyContent: 'center', gap: spacing.md },
  year: { ...typography.labelMd, color: colors.onSurface, width: 48, textAlign: 'center' },
  arrow: { padding: spacing.xs },
  row: { flexDirection: 'row', paddingVertical: spacing.xs, borderBottomWidth: 1, borderBottomColor: colors.surfaceContainer },
  head: { backgroundColor: colors.surfaceContainer, paddingHorizontal: spacing.xs },
  cell: { ...typography.bodySm, color: colors.onSurface, flex: 1, paddingHorizontal: spacing.xs },
  headText: { ...typography.labelSm, color: colors.onSurfaceVariant },
  days: { color: colors.primary, fontWeight: '500' },
  muted: { color: colors.onSurfaceVariant },
});
