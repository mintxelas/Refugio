import { StyleSheet, Text, View } from 'react-native';
import { colors, spacing, typography } from '@/theme';

/** A screen whose content comes in a later increment. */
export function Placeholder({ title }: { title: string }) {
  return (
    <View style={styles.page}>
      <Text style={styles.title}>{title}</Text>
    </View>
  );
}

const styles = StyleSheet.create({
  page: { flex: 1, padding: spacing.marginMobile, backgroundColor: colors.background },
  title: { ...typography.headlineMd, color: colors.primary },
});
