import { Link, type Href } from 'expo-router';
import { Pressable, StyleSheet, Text, View } from 'react-native';
import { Icon } from '@/components/icon';
import { colors, spacing, typography } from '@/theme';

interface ListRowProps {
  icon: string;
  title: string;
  subtitle: string;
  iconColor?: string;
  href?: Href;
}

/** An icon with two lines of text; with an href the row opens that screen. */
export function ListRow({ icon, title, subtitle, iconColor = colors.onSurfaceVariant, href }: ListRowProps) {
  const row = (
    <View style={styles.row}>
      <Icon name={icon} size={18} color={iconColor} />
      <View style={styles.text}>
        <Text style={styles.title}>{title}</Text>
        <Text style={styles.subtitle}>{subtitle}</Text>
      </View>
    </View>
  );
  if (!href) return row;
  return (
    <Link href={href} asChild>
      <Pressable accessibilityRole="link" accessibilityLabel={title}>{row}</Pressable>
    </Link>
  );
}

const styles = StyleSheet.create({
  row: { flexDirection: 'row', gap: spacing.sm, paddingVertical: spacing.xs },
  text: { flex: 1 },
  title: { ...typography.bodySm, color: colors.onSurface },
  subtitle: { ...typography.labelSm, color: colors.onSurfaceVariant },
});

/** The web marks an active medication with the primary colour. */
export const activeColor = (medication: { isActive: boolean }) =>
  medication.isActive ? colors.primary : colors.onSurfaceVariant;
