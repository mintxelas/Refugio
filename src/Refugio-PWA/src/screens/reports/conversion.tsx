import { StyleSheet, Text, View } from 'react-native';
import type { AdoptionConversionStats } from '@shared/types';
import { Card } from '@/components/card';
import { colors, spacing, typography } from '@/theme';

const months = ['Ene', 'Feb', 'Mar', 'Abr', 'May', 'Jun', 'Jul', 'Ago', 'Sep', 'Oct', 'Nov', 'Dic'];
const barHeight = 120;

/** The web's monthly bars: applied and finalized adoptions side by side, scaled to the busiest month. */
export function Conversion({ year, stats }: { year: number; stats: AdoptionConversionStats }) {
  const max = Math.max(1, ...stats.monthly.map(m => Math.max(m.applied, m.finalized)));
  return (
    <Card title={`Conversión de adopciones ${year}`}>
      <View style={styles.legend}>
        <Legend color={colors.primary} label={`Solicitadas: ${stats.totalApplied}`} />
        <Legend color={colors.secondary} label={`Finalizadas: ${stats.totalFinalized}`} />
      </View>
      <View style={styles.chart}>
        {months.map((m, i) => {
          const data = stats.monthly.find(d => d.month === i + 1) ?? { applied: 0, finalized: 0 };
          return (
            <View key={m} style={styles.month} accessible accessibilityLabel={`${m}: ${data.applied} solicitadas, ${data.finalized} finalizadas`}>
              <View style={styles.bars}>
                <View style={[styles.bar, { height: (data.applied / max) * barHeight, backgroundColor: colors.primary }]} />
                <View style={[styles.bar, { height: (data.finalized / max) * barHeight, backgroundColor: colors.secondary }]} />
              </View>
              <Text style={styles.monthLabel}>{m}</Text>
            </View>
          );
        })}
      </View>
    </Card>
  );
}

function Legend({ color, label }: { color: string; label: string }) {
  return (
    <View style={styles.legendItem}>
      <View style={[styles.swatch, { backgroundColor: color }]} />
      <Text style={styles.legendLabel}>{label}</Text>
    </View>
  );
}

const styles = StyleSheet.create({
  legend: { flexDirection: 'row', gap: spacing.md },
  legendItem: { flexDirection: 'row', alignItems: 'center', gap: spacing.xs },
  swatch: { width: 12, height: 12, borderRadius: 2 },
  legendLabel: { ...typography.labelSm, color: colors.onSurface },
  chart: { flexDirection: 'row', alignItems: 'flex-end', gap: 2, height: barHeight + 20 },
  month: { flex: 1, alignItems: 'center', gap: 2 },
  bars: { flexDirection: 'row', alignItems: 'flex-end', gap: 1, width: '100%' },
  bar: { flex: 1, opacity: 0.7, borderTopLeftRadius: 2, borderTopRightRadius: 2 },
  monthLabel: { ...typography.labelSm, fontSize: 10, color: colors.onSurfaceVariant },
});
