import { useLocalSearchParams, useRouter } from 'expo-router';
import { useState } from 'react';
import { Pressable, ScrollView, StyleSheet, Text, View } from 'react-native';
import { actionErrorMessage } from '@shared/api/errors';
import { DELETED_KINDS, deletedKind, type DeletedKind, type DeletedRecord } from '@shared/deletedRecords';
import { FilterChip } from '@/components/filter-chip';
import { form } from '@/components/form-styles';
import { Loading } from '@/components/loading';
import { confirm } from '@/confirm';
import { useLoad } from '@/hooks/use-load';
import { useSessionGuard } from '@/hooks/use-session-guard';
import { colors, radius, spacing, typography } from '@/theme';

/** The web's Deleted Records: one chip per kind (in the URL as ?tab=), and its records as cards. Manager only. */
export function Deleted() {
  const router = useRouter();
  const { tab } = useLocalSearchParams<{ tab?: string }>();
  const kind = deletedKind(tab);

  return (
    <ScrollView style={styles.page} contentContainerStyle={styles.content}>
      <View style={styles.chips} accessibilityRole="radiogroup">
        {DELETED_KINDS.map(k => (
          <FilterChip key={k.key} label={k.label} selected={k.key === kind.key} onPress={() => router.setParams({ tab: k.key })} />
        ))}
      </View>
      <Records key={kind.key} kind={kind} />
    </ScrollView>
  );
}

function Records({ kind }: { kind: DeletedKind }) {
  const guard = useSessionGuard();
  const { data, setData, loading, failed } = useLoad(() => kind.load(), []);
  const [error, setError] = useState<string | null>(null);

  if (loading) return <Loading />;
  if (failed || !data) return <Text style={form.error}>Error al cargar los datos.</Text>;

  // Drops the record only when the server accepted the action.
  const run = async (action: () => Promise<void>, id: number) => {
    setError(null);
    try {
      await guard(action());
      setData(data.filter(r => r.id !== id));
    } catch (e) {
      setError(actionErrorMessage(e));
    }
  };
  const purge = async (id: number) => {
    if (await confirm('¿Eliminar permanentemente?')) await run(() => kind.purge(id), id);
  };

  return (
    <>
      {error ? <Text style={form.error} accessibilityRole="alert">{error}</Text> : null}
      {data.length === 0 ? <Text style={styles.empty}>No hay registros eliminados.</Text> : data.map(item => (
        <RecordCard key={item.id} kind={kind} item={item}
          onRestore={(kind.canRestore?.(item) ?? true) ? () => run(() => kind.restore(item.id), item.id) : undefined}
          onPurge={() => purge(item.id)} />
      ))}
    </>
  );
}

/** The web's table row as a card: the first column is the title, the others "Heading: value". */
function RecordCard({ kind, item, onRestore, onPurge }: {
  kind: DeletedKind; item: DeletedRecord; onRestore?: () => void; onPurge: () => void;
}) {
  const [title, ...cells] = kind.row(item);
  const headings = kind.columns.slice(1);
  const deletedOn = cells.pop();
  return (
    <View style={styles.card}>
      <Text style={styles.title}>{title}</Text>
      <Text style={styles.detail}>{cells.map((c, i) => `${headings[i]}: ${c}`).join(' · ')}</Text>
      <Text style={styles.small}>{`Eliminado: ${deletedOn}`}</Text>
      <View style={styles.actions}>
        {onRestore ? <Action label="Restaurar" title={title} color={colors.primary} onPress={onRestore} /> : null}
        <Action label="Purgar" title={title} color={colors.error} onPress={onPurge} />
      </View>
    </View>
  );
}

function Action({ label, title, color, onPress }: { label: string; title: string; color: string; onPress: () => void }) {
  return (
    <Pressable accessibilityRole="button" accessibilityLabel={`${label} ${title}`} onPress={onPress} hitSlop={8}>
      <Text style={[styles.action, { color }]}>{label}</Text>
    </Pressable>
  );
}

const styles = StyleSheet.create({
  page: { flex: 1, backgroundColor: colors.background },
  content: { padding: spacing.marginMobile, gap: spacing.sm },
  chips: { flexDirection: 'row', flexWrap: 'wrap', gap: spacing.xs },
  empty: { ...typography.bodySm, color: colors.onSurfaceVariant, textAlign: 'center', padding: spacing.md },
  card: {
    backgroundColor: colors.surfaceContainerLowest, borderRadius: radius.xl, borderWidth: 1,
    borderColor: colors.outlineVariant, padding: spacing.sm, gap: 2,
  },
  title: { ...typography.labelMd, color: colors.onSurface },
  detail: { ...typography.bodySm, color: colors.onSurfaceVariant },
  small: { ...typography.labelSm, color: colors.onSurfaceVariant },
  actions: { flexDirection: 'row', justifyContent: 'flex-end', gap: spacing.md, marginTop: spacing.xs },
  action: { ...typography.labelMd },
});
