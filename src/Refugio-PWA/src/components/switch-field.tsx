import { StyleSheet, Switch, Text, View } from 'react-native';
import { form } from '@/components/form-styles';
import { colors, spacing } from '@/theme';

/** The web's labelled checkbox, as a phone switch. */
export function SwitchField({ label, value, onChange }: { label: string; value: boolean; onChange: (value: boolean) => void }) {
  return (
    <View style={styles.row}>
      <Switch accessibilityLabel={label} value={value} onValueChange={onChange}
        trackColor={{ true: colors.primary, false: colors.outlineVariant }} />
      <Text style={form.label}>{label}</Text>
    </View>
  );
}

const styles = StyleSheet.create({ row: { flexDirection: 'row', alignItems: 'center', gap: spacing.sm } });
