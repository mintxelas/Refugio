import { ScrollView, StyleSheet, Text, View } from 'react-native';
import { financeApi } from '@shared/api/finance';
import { formatEuro } from '@shared/format';
import type { MonthSummary } from '@shared/types';
import { form } from '@/components/form-styles';
import { Loading } from '@/components/loading';
import { useLoad } from '@/hooks/use-load';
import { colors, radius, spacing, typography } from '@/theme';

/** The web's Resumen for the current year: the two totals, then one row per month. */
export function Summary() {
  const year = new Date().getFullYear();
  const { data, loading, failed } = useLoad(() => financeApi.getSummary(year), [year]);
  if (loading) return <Loading />;

  return (
    <ScrollView contentContainerStyle={styles.content}>
      {failed || !data ? <Text style={form.error}>Error al cargar los datos.</Text> : (
        <>
          <View style={styles.totals}>
            <Total label="Total ingresos" amount={data.totalIncome} color={colors.primary} />
            <Total label="Total gastos" amount={data.totalExpenses} color={colors.error} />
          </View>
          <View style={styles.card}>
            {data.monthly.map(m => <Month key={m.month} year={year} month={m} />)}
          </View>
        </>
      )}
    </ScrollView>
  );
}

function Total({ label, amount, color }: { label: string; amount: number; color: string }) {
  return (
    <View style={[styles.card, styles.total]}>
      <Text style={styles.small}>{label}</Text>
      <Text style={[styles.totalAmount, { color }]}>{formatEuro(amount)}</Text>
    </View>
  );
}

function Month({ year, month }: { year: number; month: MonthSummary }) {
  const net = month.income - month.expenses;
  return (
    <View style={styles.month}>
      <View>
        <Text style={styles.monthName}>{new Date(year, month.month - 1).toLocaleString('es-ES', { month: 'long' })}</Text>
        <Text style={[styles.small, { color: colors.primary }]}>{`Ingresos ${formatEuro(month.income)}`}</Text>
        <Text style={[styles.small, { color: colors.error }]}>{`Gastos ${formatEuro(month.expenses)}`}</Text>
      </View>
      <Text style={[styles.net, { color: net >= 0 ? colors.primary : colors.error }]}>{`Neto ${formatEuro(net)}`}</Text>
    </View>
  );
}

const styles = StyleSheet.create({
  content: { paddingHorizontal: spacing.marginMobile, paddingBottom: spacing.marginMobile, gap: spacing.sm },
  totals: { flexDirection: 'row', gap: spacing.sm },
  card: {
    backgroundColor: colors.surfaceContainerLowest, borderRadius: radius.xl, borderWidth: 1,
    borderColor: colors.outlineVariant, padding: spacing.md,
  },
  total: { flex: 1, alignItems: 'center', gap: spacing.xs },
  totalAmount: { ...typography.headlineMd, fontSize: 20, lineHeight: 28 },
  month: {
    flexDirection: 'row', justifyContent: 'space-between', alignItems: 'center', paddingVertical: spacing.sm,
    borderBottomWidth: 1, borderBottomColor: colors.surfaceContainer,
  },
  monthName: { ...typography.bodyMd, color: colors.onSurface },
  net: { ...typography.labelMd },
  small: { ...typography.labelSm, color: colors.onSurfaceVariant },
});
