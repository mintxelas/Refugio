import { Link, useRouter } from 'expo-router';
import { useState } from 'react';
import { ActivityIndicator, FlatList, Pressable, ScrollView, StyleSheet, Text, View } from 'react-native';
import { volunteersApi } from '@shared/api/volunteers';
import { ROLE_LABELS, VOLUNTEER_STATUS_LABELS } from '@shared/labels';
import type { VolunteerCounts, VolunteerDto, VolunteerStatus } from '@shared/types';
import { FilterChip } from '@/components/filter-chip';
import { form } from '@/components/form-styles';
import { Icon } from '@/components/icon';
import { shortDate } from '@/dates';
import { useLoad } from '@/hooks/use-load';
import { usePagedList } from '@/hooks/use-paged-list';
import { colors, radius, spacing, typography } from '@/theme';

const statuses = Object.keys(VOLUNTEER_STATUS_LABELS) as VolunteerStatus[];

/** The web's volunteer table as cards: counts, a status filter and infinite scroll. Manager only (see the layout). */
export function Volunteers() {
  const router = useRouter();
  const [status, setStatus] = useState<VolunteerStatus | undefined>();
  const counts = useLoad(() => volunteersApi.counts(), []);
  const { items, loading, failed, loadMore } = usePagedList(status ?? '', page => volunteersApi.paged(status, page));

  return (
    <View style={styles.page}>
      <View style={styles.header}>
        <Pressable accessibilityRole="button" accessibilityLabel="Añadir voluntario" style={styles.add}
          onPress={() => router.push('/volunteers/new')}>
          <Icon name="person_add" color={colors.onPrimary} size={20} />
          <Text style={form.buttonText}>Añadir voluntario</Text>
        </Pressable>
        {counts.data ? <Counts counts={counts.data} /> : null}
      </View>
      <ScrollView horizontal showsHorizontalScrollIndicator={false} style={styles.chipsBar} contentContainerStyle={styles.chips}
        accessibilityRole="radiogroup">
        <FilterChip label="Todos" selected={!status} onPress={() => setStatus(undefined)} />
        {statuses.map(s => <FilterChip key={s} label={VOLUNTEER_STATUS_LABELS[s]} selected={status === s} onPress={() => setStatus(s)} />)}
      </ScrollView>
      {failed ? <Text style={[form.error, styles.message]}>Error al cargar voluntarios.</Text> : null}
      <FlatList
        testID="volunteers-list"
        data={items}
        keyExtractor={v => String(v.id)}
        renderItem={({ item }) => <VolunteerCard volunteer={item} />}
        onEndReached={loadMore}
        onEndReachedThreshold={0.5}
        contentContainerStyle={styles.list}
        ListFooterComponent={loading ? <ActivityIndicator color={colors.primary} style={styles.message} /> : undefined}
      />
    </View>
  );
}

function Counts({ counts }: { counts: VolunteerCounts }) {
  const cells = [
    { label: 'Total', value: counts.total, color: colors.primary },
    { label: 'Activos', value: counts.active, color: colors.primary },
    { label: 'Pendientes', value: counts.pending, color: colors.secondary },
  ];
  return (
    <View style={styles.counts}>
      {cells.map(c => (
        <View key={c.label} style={styles.count} accessible accessibilityLabel={`${c.label}: ${c.value}`}>
          <Text style={styles.small}>{c.label}</Text>
          <Text style={[styles.countValue, { color: c.color }]}>{c.value}</Text>
        </View>
      ))}
    </View>
  );
}

function VolunteerCard({ volunteer: v }: { volunteer: VolunteerDto }) {
  return (
    <Link href={`/volunteers/${v.id}`} asChild>
      <Pressable style={styles.card} accessibilityRole="link" accessibilityLabel={v.name}>
        <View style={styles.avatar}><Text style={styles.initial}>{v.name.charAt(0).toUpperCase()}</Text></View>
        <View style={styles.facts}>
          <Text style={styles.name}>{v.name}</Text>
          <Text style={styles.detail}>{`${ROLE_LABELS[v.role] ?? v.role} · ${VOLUNTEER_STATUS_LABELS[v.status]}`}</Text>
          <Text style={styles.detail}>{[v.email, v.phone].filter(Boolean).join(' · ')}</Text>
          <Text style={styles.small}>{`Alta: ${shortDate(v.joinDate)}`}</Text>
        </View>
      </Pressable>
    </Link>
  );
}

const styles = StyleSheet.create({
  page: { flex: 1, backgroundColor: colors.background },
  header: { gap: spacing.sm, paddingHorizontal: spacing.marginMobile, paddingTop: spacing.marginMobile },
  counts: { flexDirection: 'row', gap: spacing.xs },
  count: {
    flex: 1, alignItems: 'center', backgroundColor: colors.surfaceContainerLowest, borderRadius: radius.lg,
    borderWidth: 1, borderColor: colors.outlineVariant, paddingVertical: spacing.xs,
  },
  countValue: { ...typography.headlineMd, fontSize: 20, lineHeight: 28 },
  add: {
    alignSelf: 'flex-end', flexDirection: 'row', alignItems: 'center', gap: spacing.xs, backgroundColor: colors.primary,
    borderRadius: radius.lg, paddingHorizontal: spacing.sm, paddingVertical: spacing.base,
  },
  // react-native-web gives a ScrollView flexShrink 1: the list below would squeeze the chips.
  chipsBar: { flexGrow: 0, flexShrink: 0 },
  chips: { gap: spacing.xs, paddingHorizontal: spacing.marginMobile, paddingVertical: spacing.sm },
  message: { margin: spacing.marginMobile },
  list: { paddingHorizontal: spacing.marginMobile, paddingBottom: spacing.marginMobile, gap: spacing.sm },
  card: {
    flexDirection: 'row', gap: spacing.sm, padding: spacing.sm, borderRadius: radius.xl,
    backgroundColor: colors.surfaceContainerLowest, borderWidth: 1, borderColor: colors.outlineVariant,
  },
  avatar: {
    width: 36, height: 36, borderRadius: radius.full, backgroundColor: colors.primaryFixed,
    alignItems: 'center', justifyContent: 'center',
  },
  initial: { ...typography.labelMd, color: colors.onPrimaryFixed },
  facts: { flex: 1, gap: 2 },
  name: { ...typography.labelMd, color: colors.onSurface },
  detail: { ...typography.bodySm, color: colors.onSurfaceVariant },
  small: { ...typography.labelSm, color: colors.onSurfaceVariant },
});
