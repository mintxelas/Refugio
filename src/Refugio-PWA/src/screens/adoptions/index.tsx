import { useRouter } from 'expo-router';
import { useState } from 'react';
import { FlatList, Linking, Pressable, ScrollView, StyleSheet, Text, View } from 'react-native';
import { adoptionsApi } from '@shared/api/adoptions';
import { actionErrorMessage } from '@shared/api/errors';
import { ADOPTION_STATUS_LABELS } from '@shared/labels';
import type { AdoptionDto, AdoptionStatus } from '@shared/types';
import { useAuth } from '@/auth/auth-context';
import { FilterChip } from '@/components/filter-chip';
import { form } from '@/components/form-styles';
import { Icon } from '@/components/icon';
import { Loading } from '@/components/loading';
import { confirm } from '@/confirm';
import { useLoad } from '@/hooks/use-load';
import { useSessionGuard } from '@/hooks/use-session-guard';
import { AdoptionCard } from '@/screens/adoptions/adoption-card';
import { colors, radius, spacing, typography } from '@/theme';

const pipeline: AdoptionStatus[] = ['Applied', 'Interview', 'HomeCheck', 'Approved', 'Finalized'];
const pageSize = 5;

/** The web's kanban on a phone: one chip per column with its count, and the chosen column's cards below. */
export function Adoptions() {
  const router = useRouter();
  const guard = useSessionGuard();
  const isManager = useAuth().user?.role === 'Manager';
  const { data, setData, loading, failed } = useLoad(() => adoptionsApi.list(), []);
  const [stage, setStage] = useState<AdoptionStatus>('Applied');
  const [limits, setLimits] = useState<Partial<Record<AdoptionStatus, number>>>({});
  const [actionError, setActionError] = useState<string | null>(null);

  if (loading) return <Loading />;
  const adoptions = data ?? [];
  const inStage = (s: AdoptionStatus) => adoptions.filter(a => a.status === s);
  const rejected = inStage('Rejected');
  const stages = rejected.length > 0 ? [...pipeline, 'Rejected' as const] : pipeline;
  const cards = inStage(stage);
  const limit = limits[stage] ?? pageSize;

  const replace = (id: number, changes: Partial<AdoptionDto>) =>
    setData(adoptions.map(a => (a.id === id ? { ...a, ...changes } : a)));

  const act = async (action: () => Promise<void>) => {
    setActionError(null);
    try { await action(); } catch (e) { setActionError(actionErrorMessage(e)); }
  };

  const advance = (id: number) => act(async () => {
    const advanced = await guard(adoptionsApi.advance(id));
    replace(id, { status: advanced.status, updatedAt: advanced.updatedAt });
  });

  const reject = (id: number) => act(async () => {
    if (!(await confirm('¿Rechazar esta adopción?'))) return;
    await guard(adoptionsApi.updateStatus(id, 'Rejected'));
    replace(id, { status: 'Rejected' });
  });

  return (
    <View style={styles.page}>
      <View style={styles.header}>
        <Text style={styles.title}>Adopciones</Text>
        <View style={styles.headerActions}>
          {isManager ? (
            <Pressable accessibilityRole="button" accessibilityLabel="Descargar CSV" style={styles.csv}
              onPress={() => Linking.openURL('/api/export/adoptions')}>
              <Icon name="download" color={colors.onSurface} size={20} />
            </Pressable>
          ) : null}
          <Pressable accessibilityRole="button" accessibilityLabel="Nueva solicitud" style={styles.add}
            onPress={() => router.push('/adoptions/new')}>
            <Icon name="add" color={colors.onPrimary} size={20} />
            <Text style={form.buttonText}>Nueva solicitud</Text>
          </Pressable>
        </View>
      </View>

      <ScrollView horizontal showsHorizontalScrollIndicator={false} style={styles.chipsBar} contentContainerStyle={styles.chips}
        accessibilityRole="radiogroup">
        {stages.map(s => (
          <FilterChip key={s} label={`${ADOPTION_STATUS_LABELS[s]} (${inStage(s).length})`} selected={s === stage}
            onPress={() => setStage(s)} />
        ))}
      </ScrollView>

      {failed ? <Text style={[form.error, styles.message]}>Error al cargar las adopciones.</Text> : null}
      {actionError ? <Text style={[form.error, styles.message]}>{actionError}</Text> : null}
      <FlatList
        data={cards.slice(0, limit)}
        keyExtractor={a => String(a.id)}
        renderItem={({ item }) => (
          <AdoptionCard adoption={item} canAdvance={isManager && stage !== 'Finalized' && stage !== 'Rejected'}
            onAdvance={() => advance(item.id)} onReject={() => reject(item.id)} />
        )}
        contentContainerStyle={styles.list}
        ListFooterComponent={cards.length > limit ? (
          <Pressable accessibilityRole="button" accessibilityLabel={`Ver más (${cards.length - limit} más)`} style={styles.more}
            onPress={() => setLimits(l => ({ ...l, [stage]: limit + pageSize }))}>
            <Text style={styles.moreLabel}>{`Ver más (${cards.length - limit} más)`}</Text>
          </Pressable>
        ) : undefined}
      />
    </View>
  );
}

const styles = StyleSheet.create({
  page: { flex: 1, backgroundColor: colors.background },
  header: {
    flexDirection: 'row', alignItems: 'center', justifyContent: 'space-between',
    paddingHorizontal: spacing.marginMobile, paddingTop: spacing.marginMobile,
  },
  title: { ...typography.headlineMd, color: colors.primary },
  headerActions: { flexDirection: 'row', gap: spacing.xs },
  // Icon only: with its label the row overflows a phone screen.
  csv: {
    alignItems: 'center', justifyContent: 'center', borderWidth: 1, borderColor: colors.outlineVariant,
    borderRadius: radius.lg, padding: spacing.base,
  },
  add: {
    flexDirection: 'row', alignItems: 'center', gap: spacing.xs, backgroundColor: colors.primary,
    borderRadius: radius.lg, paddingHorizontal: spacing.sm, paddingVertical: spacing.base,
  },
  // react-native-web gives a ScrollView flexShrink 1: the list below would squeeze the chips.
  chipsBar: { flexGrow: 0, flexShrink: 0 },
  chips: { gap: spacing.xs, paddingHorizontal: spacing.marginMobile, paddingVertical: spacing.sm },
  message: { marginHorizontal: spacing.marginMobile, marginBottom: spacing.sm },
  list: { paddingHorizontal: spacing.marginMobile, paddingBottom: spacing.marginMobile, gap: spacing.sm },
  more: { padding: spacing.sm, alignItems: 'center' },
  moreLabel: { ...typography.labelSm, color: colors.primary },
});
