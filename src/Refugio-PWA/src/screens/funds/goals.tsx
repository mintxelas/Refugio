import { Link } from 'expo-router';
import { ScrollView, StyleSheet, Text, View } from 'react-native';
import { financeApi } from '@shared/api/finance';
import { formatEuro } from '@shared/format';
import type { GoalDto } from '@shared/types';
import { form } from '@/components/form-styles';
import { Loading } from '@/components/loading';
import { shortDate } from '@/dates';
import { useLoad } from '@/hooks/use-load';
import { DeleteLink } from '@/screens/funds/money-row';
import { colors, radius, spacing, typography } from '@/theme';

type Remove = (question: string, remove: () => Promise<void>, reload: () => void) => void;

export function Goals({ canDelete, remove }: { canDelete: boolean; remove: Remove }) {
  const { data, setData, loading, failed } = useLoad(() => financeApi.getGoals(), []);
  if (loading) return <Loading />;
  const reload = () => financeApi.getGoals().then(setData);

  return (
    <ScrollView contentContainerStyle={styles.list}>
      {failed ? <Text style={form.error}>Error al cargar los datos.</Text> : null}
      {(data ?? []).map(g => (
        <GoalCard key={g.id} goal={g}
          onDelete={canDelete ? () => remove('¿Eliminar objetivo?', () => financeApi.deleteGoal(g.id), reload) : undefined} />
      ))}
    </ScrollView>
  );
}

function GoalCard({ goal, onDelete }: { goal: GoalDto; onDelete?: () => void }) {
  return (
    <View style={styles.card}>
      <Link href={`/funds/goals/${goal.id}`} style={styles.title} accessibilityRole="link" accessibilityLabel={goal.title}>{goal.title}</Link>
      {goal.description ? <Text style={styles.description}>{goal.description}</Text> : null}
      <View style={styles.track}>
        <View style={[styles.bar, { width: `${goal.progressPercent}%` }]} />
      </View>
      <View style={styles.amounts}>
        <Text style={styles.small}>{`${formatEuro(goal.currentAmount)} recaudado`}</Text>
        <Text style={styles.small}>{`${goal.progressPercent}% de ${formatEuro(goal.targetAmount)}`}</Text>
      </View>
      {goal.deadline ? <Text style={styles.small}>{`Fecha límite: ${shortDate(goal.deadline)}`}</Text> : null}
      {onDelete ? <DeleteLink label={`Eliminar ${goal.title}`} onPress={onDelete} /> : null}
    </View>
  );
}

const styles = StyleSheet.create({
  list: { paddingHorizontal: spacing.marginMobile, paddingBottom: spacing.marginMobile, gap: spacing.sm },
  card: {
    backgroundColor: colors.surfaceContainerLowest, borderRadius: radius.xl, borderWidth: 1,
    borderColor: colors.outlineVariant, padding: spacing.md, gap: spacing.xs,
  },
  title: { ...typography.headlineMd, fontSize: 20, lineHeight: 28, color: colors.onSurface },
  description: { ...typography.bodySm, color: colors.onSurfaceVariant },
  track: { height: 8, backgroundColor: colors.surfaceContainer, borderRadius: radius.full, overflow: 'hidden' },
  bar: { height: '100%', backgroundColor: colors.primary, borderRadius: radius.full },
  amounts: { flexDirection: 'row', justifyContent: 'space-between' },
  small: { ...typography.labelSm, color: colors.onSurfaceVariant },
});
