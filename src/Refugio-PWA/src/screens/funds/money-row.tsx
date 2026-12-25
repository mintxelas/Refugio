import { Link, type Href } from 'expo-router';
import { Pressable, StyleSheet, Text, View } from 'react-native';
import { colors, radius, spacing, typography } from '@/theme';

/** One row of the web's donations or expenses table as a card: the title opens the edit. */
export function MoneyRow({ title, details, amount, amountColor, notes, href, onDelete }: {
  title: string;
  details: string;
  amount: string;
  amountColor: string;
  notes: string | null;
  href: Href;
  /** Only a Manager deletes: without it there is no button. */
  onDelete?: () => void;
}) {
  return (
    <View style={styles.card}>
      <View style={styles.top}>
        <Link href={href} style={styles.title} numberOfLines={1} accessibilityRole="link" accessibilityLabel={title}>{title}</Link>
        <Text style={[styles.amount, { color: amountColor }]}>{amount}</Text>
      </View>
      <Text style={styles.small}>{details}</Text>
      {notes ? <Text style={styles.small} numberOfLines={2}>{notes}</Text> : null}
      {onDelete ? <DeleteLink label={`Eliminar ${title}`} onPress={onDelete} /> : null}
    </View>
  );
}

/** The web's small red "Elim." action, named after the record for assistive tech. */
export function DeleteLink({ label, onPress }: { label: string; onPress: () => void }) {
  return (
    <Pressable accessibilityRole="button" accessibilityLabel={label} onPress={onPress} hitSlop={8} style={styles.delete}>
      <Text style={styles.deleteLabel}>Eliminar</Text>
    </Pressable>
  );
}

const styles = StyleSheet.create({
  card: {
    backgroundColor: colors.surfaceContainerLowest, borderRadius: radius.xl, borderWidth: 1,
    borderColor: colors.outlineVariant, padding: spacing.md, gap: spacing.xs,
  },
  top: { flexDirection: 'row', alignItems: 'center', justifyContent: 'space-between', gap: spacing.sm },
  title: { ...typography.labelMd, color: colors.onSurface, flexShrink: 1 },
  amount: { ...typography.labelMd },
  small: { ...typography.labelSm, color: colors.onSurfaceVariant },
  delete: { alignSelf: 'flex-end' },
  deleteLabel: { ...typography.labelSm, color: colors.error },
});
