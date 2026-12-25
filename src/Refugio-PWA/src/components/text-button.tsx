import { Pressable, StyleSheet, Text } from 'react-native';
import { Icon } from '@/components/icon';
import { colors, spacing, typography } from '@/theme';

/** A small primary-coloured action with an icon, as the web's "Añadir" links. */
export function TextButton({ icon, label, onPress }: { icon: string; label: string; onPress: () => void }) {
  return (
    <Pressable accessibilityRole="button" accessibilityLabel={label} onPress={onPress} style={styles.button} hitSlop={8}>
      <Icon name={icon} size={16} color={colors.primary} />
      <Text style={styles.label}>{label}</Text>
    </Pressable>
  );
}

const styles = StyleSheet.create({
  button: { flexDirection: 'row', alignItems: 'center', gap: spacing.xs },
  label: { ...typography.labelSm, color: colors.primary },
});
