import { useRouter, type Href } from 'expo-router';
import { Pressable, ScrollView, StyleSheet, Text } from 'react-native';
import { useAuth } from '@/auth/auth-context';
import { Icon } from '@/components/icon';
import { colors, spacing, typography } from '@/theme';

interface Entry {
  href: Href;
  icon: string;
  label: string;
  managerOnly?: boolean;
}

/** The web sidebar entries that have no tab, in the sidebar's order, then the top bar's account actions. */
const entries: Entry[] = [
  { href: '/health', icon: 'medical_services', label: 'Salud' },
  { href: '/calendar', icon: 'calendar_month', label: 'Calendario' },
  { href: '/volunteers', icon: 'group', label: 'Voluntarios', managerOnly: true },
  { href: '/reports', icon: 'bar_chart', label: 'Informes' },
  { href: '/admin/deleted', icon: 'admin_panel_settings', label: 'Eliminados', managerOnly: true },
  { href: '/settings', icon: 'settings', label: 'Ajustes', managerOnly: true },
  { href: '/change-password', icon: 'lock', label: 'Cambiar contraseña' },
];

export function More() {
  const { user, logout } = useAuth();
  const router = useRouter();
  const visible = entries.filter(entry => !entry.managerOnly || user?.role === 'Manager');

  return (
    <ScrollView style={styles.page}>
      <Text style={styles.title}>Más</Text>
      {visible.map(entry => (
        <Row key={entry.label} icon={entry.icon} label={entry.label} onPress={() => router.push(entry.href)} />
      ))}
      <Row icon="logout" label="Cerrar sesión" onPress={logout} />
    </ScrollView>
  );
}

function Row({ icon, label, onPress }: { icon: string; label: string; onPress: () => void }) {
  return (
    <Pressable style={styles.row} onPress={onPress} accessibilityRole="button">
      <Icon name={icon} color={colors.onSurfaceVariant} />
      <Text style={styles.label}>{label}</Text>
      <Icon name="chevron_right" color={colors.outline} />
    </Pressable>
  );
}

const styles = StyleSheet.create({
  page: { flex: 1, backgroundColor: colors.background },
  title: { ...typography.headlineMd, color: colors.primary, padding: spacing.marginMobile },
  row: {
    flexDirection: 'row', alignItems: 'center', gap: spacing.sm, minHeight: 56,
    paddingHorizontal: spacing.marginMobile, borderBottomWidth: 1, borderBottomColor: colors.outlineVariant,
    backgroundColor: colors.surfaceContainerLowest,
  },
  label: { ...typography.bodyMd, color: colors.onSurface, flex: 1 },
});
