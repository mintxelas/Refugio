import { useLocalSearchParams, useRouter, type Href } from 'expo-router';
import { useState } from 'react';
import { Linking, Pressable, StyleSheet, Text, View } from 'react-native';
import { actionErrorMessage } from '@shared/api/errors';
import { useAuth } from '@/auth/auth-context';
import { form } from '@/components/form-styles';
import { Icon } from '@/components/icon';
import { SegmentedControl } from '@/components/segmented-control';
import { confirm } from '@/confirm';
import { useSessionGuard } from '@/hooks/use-session-guard';
import { Goals } from '@/screens/funds/goals';
import { Donations, Expenses } from '@/screens/funds/movements';
import { Summary } from '@/screens/funds/summary';
import { colors, radius, spacing, typography } from '@/theme';

type Tab = 'donations' | 'expenses' | 'goals' | 'summary';

const segments: { value: Tab; label: string }[] = [
  { value: 'donations', label: 'Donaciones' },
  { value: 'expenses', label: 'Gastos' },
  { value: 'goals', label: 'Objetivos' },
  { value: 'summary', label: 'Resumen' },
];

/** What the header offers on each segment, as the web's buttons over its tabs. */
const actions: Record<Tab, { add?: { href: Href; label: string }; csv?: string }> = {
  donations: { add: { href: '/funds/donations/new', label: 'Añadir' }, csv: '/api/export/donations' },
  expenses: { add: { href: '/funds/expenses/new', label: 'Añadir' }, csv: '/api/export/expenses' },
  goals: { add: { href: '/funds/goals/new', label: 'Añadir objetivo' } },
  summary: {},
};

export function Funds() {
  const router = useRouter();
  const guard = useSessionGuard();
  const isManager = useAuth().user?.role === 'Manager';
  const { tab = 'donations' } = useLocalSearchParams<{ tab?: Tab }>();
  const [actionError, setActionError] = useState<string | null>(null);
  const { add, csv } = actions[tab];

  const remove = async (question: string, call: () => Promise<void>, reload: () => void) => {
    if (!(await confirm(question))) return;
    setActionError(null);
    try {
      await guard(call());
      reload();
    } catch (e) {
      setActionError(actionErrorMessage(e));
    }
  };

  return (
    <View style={styles.page}>
      <View style={styles.header}>
        <Text style={styles.title}>Fondos</Text>
        <View style={styles.headerActions}>
          {isManager && csv ? (
            <Pressable accessibilityRole="button" accessibilityLabel="Descargar CSV" style={styles.csv} onPress={() => Linking.openURL(csv)}>
              <Icon name="download" color={colors.onSurface} size={20} />
            </Pressable>
          ) : null}
          {add ? (
            <Pressable accessibilityRole="button" accessibilityLabel={add.label} style={styles.add} onPress={() => router.push(add.href)}>
              <Icon name="add" color={colors.onPrimary} size={20} />
              <Text style={form.buttonText}>{add.label}</Text>
            </Pressable>
          ) : null}
        </View>
      </View>
      <View style={styles.segments}>
        <SegmentedControl segments={segments} value={tab} onChange={t => { setActionError(null); router.setParams({ tab: t }); }} />
      </View>
      {actionError ? <Text style={[form.error, styles.message]}>{actionError}</Text> : null}
      {tab === 'donations' ? <Donations canDelete={isManager} remove={remove} /> : null}
      {tab === 'expenses' ? <Expenses canDelete={isManager} remove={remove} /> : null}
      {tab === 'goals' ? <Goals canDelete={isManager} remove={remove} /> : null}
      {tab === 'summary' ? <Summary /> : null}
    </View>
  );
}

const styles = StyleSheet.create({
  page: { flex: 1, backgroundColor: colors.background },
  header: {
    flexDirection: 'row', alignItems: 'center', justifyContent: 'space-between', minHeight: 44,
    paddingHorizontal: spacing.marginMobile, paddingTop: spacing.marginMobile,
  },
  title: { ...typography.headlineMd, color: colors.primary },
  headerActions: { flexDirection: 'row', gap: spacing.xs },
  csv: {
    alignItems: 'center', justifyContent: 'center', borderWidth: 1, borderColor: colors.outlineVariant,
    borderRadius: radius.lg, padding: spacing.base,
  },
  add: {
    flexDirection: 'row', alignItems: 'center', gap: spacing.xs, backgroundColor: colors.primary,
    borderRadius: radius.lg, paddingHorizontal: spacing.sm, paddingVertical: spacing.base,
  },
  segments: { paddingHorizontal: spacing.marginMobile, paddingVertical: spacing.sm },
  message: { marginHorizontal: spacing.marginMobile, marginBottom: spacing.sm },
});
