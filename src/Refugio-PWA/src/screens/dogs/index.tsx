import { Link, useRouter } from 'expo-router';
import { useState } from 'react';
import { ActivityIndicator, FlatList, Pressable, ScrollView, StyleSheet, Text, TextInput, View } from 'react-native';
import { dogsApi } from '@shared/api/dogs';
import { DOG_STATUS_LABELS } from '@shared/labels';
import type { DogDto, DogStatus } from '@shared/types';
import { DogPhoto } from '@/components/dog-photo';
import { FilterChip } from '@/components/filter-chip';
import { form } from '@/components/form-styles';
import { Icon } from '@/components/icon';
import { DogStatusChip } from '@/components/status-chip';
import { usePagedList } from '@/hooks/use-paged-list';
import { ageAndGender } from '@/screens/dogs/dog-facts';
import { colors, radius, spacing, typography } from '@/theme';

const statuses = Object.keys(DOG_STATUS_LABELS) as DogStatus[];

export function Dogs() {
  const router = useRouter();
  const [searchInput, setSearchInput] = useState('');
  const [search, setSearch] = useState('');
  const [status, setStatus] = useState<DogStatus | undefined>();
  const { items, loading, failed, loadMore } = usePagedList(
    JSON.stringify([search, status]),
    page => dogsApi.paged(search || undefined, status, page));

  return (
    <View style={styles.page}>
      <View style={styles.header}>
        <Text style={styles.title}>Perros</Text>
        <Pressable accessibilityRole="button" accessibilityLabel="Registrar Perro" style={styles.add}
          onPress={() => router.push('/dogs/new')}>
          <Icon name="add" color={colors.onPrimary} size={20} />
          <Text style={form.buttonText}>Registrar Perro</Text>
        </Pressable>
      </View>

      <TextInput
        accessibilityLabel="Buscar perros"
        placeholder="Buscar perros..."
        style={[form.input, styles.search]}
        value={searchInput}
        onChangeText={setSearchInput}
        onSubmitEditing={() => setSearch(searchInput.trim())}
        returnKeyType="search"
        inputMode="search"
      />
      <ScrollView horizontal showsHorizontalScrollIndicator={false} style={styles.chipsBar} contentContainerStyle={styles.chips}
        accessibilityRole="radiogroup">
        <FilterChip label="Todos" selected={!status} onPress={() => setStatus(undefined)} />
        {statuses.map(s => (
          <FilterChip key={s} label={DOG_STATUS_LABELS[s]} selected={status === s} onPress={() => setStatus(s)} />
        ))}
      </ScrollView>

      {failed ? <Text style={[form.error, styles.message]}>Error al cargar los perros.</Text> : null}
      <FlatList
        testID="dogs-list"
        data={items}
        keyExtractor={dog => String(dog.id)}
        renderItem={({ item }) => <DogCard dog={item} />}
        onEndReached={loadMore}
        onEndReachedThreshold={0.5}
        contentContainerStyle={styles.list}
        ListFooterComponent={loading ? <ActivityIndicator color={colors.primary} style={styles.message} /> : undefined}
      />
    </View>
  );
}

function DogCard({ dog }: { dog: DogDto }) {
  return (
    <Link href={`/dogs/${dog.id}`} asChild>
      <Pressable style={styles.card}>
        <DogPhoto url={dog.photoUrl} size={72} />
        <View style={styles.facts}>
          <View style={styles.nameRow}>
            <Text style={styles.name} numberOfLines={1}>{dog.name}</Text>
            <DogStatusChip status={dog.status} />
          </View>
          <Text style={styles.detail}>{dog.breed}</Text>
          <Text style={styles.small}>{ageAndGender(dog)}</Text>
        </View>
      </Pressable>
    </Link>
  );
}

const styles = StyleSheet.create({
  page: { flex: 1, backgroundColor: colors.background },
  header: {
    flexDirection: 'row', alignItems: 'center', justifyContent: 'space-between',
    paddingHorizontal: spacing.marginMobile, paddingTop: spacing.marginMobile,
  },
  title: { ...typography.headlineMd, color: colors.primary },
  add: {
    flexDirection: 'row', alignItems: 'center', gap: spacing.xs, backgroundColor: colors.primary,
    borderRadius: radius.lg, paddingHorizontal: spacing.sm, paddingVertical: spacing.base,
  },
  search: { marginHorizontal: spacing.marginMobile, marginTop: spacing.sm },
  // react-native-web gives a ScrollView flexShrink 1: the list below would squeeze the chips.
  chipsBar: { flexGrow: 0, flexShrink: 0 },
  chips: { gap: spacing.xs, paddingHorizontal: spacing.marginMobile, paddingVertical: spacing.sm },
  message: { margin: spacing.marginMobile },
  list: { paddingHorizontal: spacing.marginMobile, paddingBottom: spacing.marginMobile, gap: spacing.sm },
  card: {
    flexDirection: 'row', gap: spacing.sm, padding: spacing.sm, borderRadius: radius.xl,
    backgroundColor: colors.surfaceContainerLowest, borderWidth: 1, borderColor: colors.outlineVariant,
  },
  facts: { flex: 1, gap: 2 },
  nameRow: { flexDirection: 'row', alignItems: 'center', justifyContent: 'space-between', gap: spacing.xs },
  name: { ...typography.labelMd, fontFamily: 'Montserrat', fontSize: 18, lineHeight: 24, color: colors.onSurface, flexShrink: 1 },
  detail: { ...typography.bodySm, color: colors.onSurfaceVariant },
  small: { ...typography.labelSm, color: colors.onSurfaceVariant },
});
