import { ActivityIndicator, Pressable, Text } from 'react-native';
import { form } from '@/components/form-styles';
import { Icon } from '@/components/icon';
import { colors } from '@/theme';

export function PrimaryButton({ label, icon, busy, onPress }: { label: string; icon?: string; busy?: boolean; onPress: () => void }) {
  return (
    <Pressable accessibilityRole="button" accessibilityLabel={label} style={[form.button, busy && form.busy]}
      onPress={onPress} disabled={busy}>
      {busy ? <ActivityIndicator color={colors.onPrimary} /> : null}
      {icon && !busy ? <Icon name={icon} size={18} color={colors.onPrimary} /> : null}
      <Text style={form.buttonText}>{label}</Text>
    </Pressable>
  );
}
