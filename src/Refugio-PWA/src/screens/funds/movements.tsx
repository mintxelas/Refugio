import { ActivityIndicator, FlatList, StyleSheet, Text } from 'react-native';
import { financeApi } from '@shared/api/finance';
import { formatEuro } from '@shared/format';
import { DONATION_CATEGORY_LABELS, EXPENSE_CATEGORY_LABELS } from '@shared/labels';
import type { Page } from '@shared/types';
import { form } from '@/components/form-styles';
import { shortDate } from '@/dates';
import { usePagedList } from '@/hooks/use-paged-list';
import { MoneyRow } from '@/screens/funds/money-row';
import { colors, spacing } from '@/theme';

type Remove = (question: string, remove: () => Promise<void>, reload: () => void) => void;

export function Donations({ canDelete, remove }: { canDelete: boolean; remove: Remove }) {
  return (
    <PagedMoney
      fetchPage={financeApi.getDonationsPaged}
      row={(d, reload) => (
        <MoneyRow title={d.donorName} details={`${shortDate(d.date)} · ${DONATION_CATEGORY_LABELS[d.category]}`}
          amount={formatEuro(d.amount)} amountColor={colors.primary} notes={d.notes} href={`/funds/donations/${d.id}`}
          onDelete={canDelete ? () => remove('¿Eliminar donación?', () => financeApi.deleteDonation(d.id), reload) : undefined} />
      )}
    />
  );
}

export function Expenses({ canDelete, remove }: { canDelete: boolean; remove: Remove }) {
  return (
    <PagedMoney
      fetchPage={financeApi.getExpensesPaged}
      row={(e, reload) => (
        <MoneyRow title={e.description} details={`${shortDate(e.date)} · ${EXPENSE_CATEGORY_LABELS[e.category]}`}
          amount={formatEuro(e.amount)} amountColor={colors.error} notes={e.notes} href={`/funds/expenses/${e.id}`}
          onDelete={canDelete ? () => remove('¿Eliminar gasto?', () => financeApi.deleteExpense(e.id), reload) : undefined} />
      )}
    />
  );
}

/** The web's paged table as an endless list: the next page loads at the end. */
function PagedMoney<T extends { id: number }>({ fetchPage, row }: {
  fetchPage: (page: number) => Promise<Page<T>>;
  row: (item: T, reload: () => void) => React.ReactElement;
}) {
  const { items, loading, failed, loadMore, reload } = usePagedList('', fetchPage);
  return (
    <FlatList
      testID="funds-list"
      data={items}
      keyExtractor={item => String(item.id)}
      renderItem={({ item }) => row(item, reload)}
      onEndReached={loadMore}
      onEndReachedThreshold={0.5}
      contentContainerStyle={styles.list}
      ListHeaderComponent={failed ? <Text style={form.error}>Error al cargar los datos.</Text> : undefined}
      ListFooterComponent={loading ? <ActivityIndicator color={colors.primary} /> : undefined}
    />
  );
}

const styles = StyleSheet.create({
  list: { paddingHorizontal: spacing.marginMobile, paddingBottom: spacing.marginMobile, gap: spacing.sm },
});
