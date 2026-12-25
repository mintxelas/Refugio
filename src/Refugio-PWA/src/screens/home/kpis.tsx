import { Link, type Href } from 'expo-router';
import { Pressable, StyleSheet, Text, View } from 'react-native';
import { formatEuro } from '@shared/format';
import type { DashboardStats } from '@shared/types';
import { Icon } from '@/components/icon';
import { colors, radius, spacing, typography } from '@/theme';

/** The web's four KPI cards, two by two: three open their screen, the last shows the goals' progress. */
export function Kpis({ stats }: { stats: DashboardStats }) {
  return (
    <View style={styles.grid}>
      <Kpi label="Total perros" value={stats.totalDogs} sub="En cuidado ahora" icon="pets" color={colors.primary} href="/dogs" />
      <Kpi label="Nuevas adopciones" value={stats.newAdoptions} sub="Esta semana" icon="favorite" color={colors.secondary} href="/adoptions" />
      <Kpi label="Meds urgentes" value={stats.urgentMeds} sub="Requieren atención" icon="medication" color={colors.error}
        href="/health/urgent-medications" />
      <View style={styles.card}>
        <Text style={styles.label}>Objetivo donaciones</Text>
        <Text style={[styles.value, styles.money]}>{formatEuro(stats.goalsRaised)}</Text>
        <View style={styles.track}><View style={[styles.bar, { width: `${stats.goalsPercent}%` }]} /></View>
        <Text style={styles.sub}>{`${stats.goalsPercent}% de ${formatEuro(stats.goalsTarget)}`}</Text>
      </View>
    </View>
  );
}

function Kpi({ label, value, sub, icon, color, href }: {
  label: string; value: number; sub: string; icon: string; color: string; href: Href;
}) {
  return (
    <Link href={href} asChild>
      <Pressable style={styles.card} accessibilityRole="link" accessibilityLabel={`${label}: ${value}`}>
        <Text style={styles.label}>{label}</Text>
        <Text style={[styles.value, { color }]}>{value}</Text>
        <View style={styles.subRow}>
          <Icon name={icon} size={14} color={color} />
          <Text style={[styles.sub, { color }]}>{sub}</Text>
        </View>
      </Pressable>
    </Link>
  );
}

const styles = StyleSheet.create({
  grid: { flexDirection: 'row', flexWrap: 'wrap', gap: spacing.sm },
  card: {
    flexBasis: '45%', flexGrow: 1, backgroundColor: colors.surfaceContainerLowest, borderRadius: radius.xl,
    borderWidth: 1, borderColor: colors.outlineVariant, padding: spacing.sm, gap: spacing.xs,
  },
  label: { ...typography.labelSm, color: colors.onSurfaceVariant },
  value: { ...typography.headlineMd },
  money: { fontSize: 20, color: colors.tertiary },
  subRow: { flexDirection: 'row', alignItems: 'center', gap: spacing.xs },
  sub: { ...typography.labelSm, color: colors.onSurfaceVariant, flexShrink: 1 },
  track: { height: 8, backgroundColor: colors.surfaceContainer, borderRadius: radius.full, overflow: 'hidden' },
  bar: { height: '100%', backgroundColor: colors.tertiary, borderRadius: radius.full },
});
