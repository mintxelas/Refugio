import { Pressable, StyleSheet, Text } from 'react-native';
import { Icon } from '@/components/icon';
import { colors, spacing, typography } from '@/theme';

/** The web's red Eliminar text button. */
export function DeleteButton({ onPress }: { onPress: () => void }) {
  return (
    <Pressable accessibilityRole="button" accessibilityLabel="Eliminar" style={styles.button} onPress={onPress}>
      <Icon name="delete" size={18} color={colors.error} />
      <Text style={styles.label}>Eliminar</Text>
    </Pressable>
  );
}

const styles = StyleSheet.create({
  button: { flexDirection: 'row', alignItems: 'center', justifyContent: 'center', gap: spacing.xs, padding: spacing.sm },
  label: { ...typography.labelMd, color: colors.error },
});
