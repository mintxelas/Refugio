import { useState } from 'react';
import { FlatList, Modal, Pressable, StyleSheet, Text, View } from 'react-native';
import { Field } from '@/components/fields';
import { form } from '@/components/form-styles';
import { Icon } from '@/components/icon';
import { colors, radius, spacing, typography } from '@/theme';

interface Option<T> {
  value: T;
  label: string;
}

/** The web's long select: a field that opens the options as a list over the screen. */
export function SelectField<T>({ label, placeholder, value, options, onChange }: {
  label: string;
  placeholder: string;
  value: T | null;
  options: Option<T>[];
  onChange: (value: T) => void;
}) {
  const [open, setOpen] = useState(false);
  const selected = options.find(o => o.value === value);
  const choose = (option: Option<T>) => { setOpen(false); onChange(option.value); };

  return (
    <Field label={label}>
      <Pressable accessibilityRole="button" accessibilityLabel={label} style={[form.input, styles.field]} onPress={() => setOpen(true)}>
        <Text style={selected ? styles.value : styles.placeholder}>{selected?.label ?? placeholder}</Text>
        <Icon name="expand_more" size={20} color={colors.onSurfaceVariant} />
      </Pressable>
      <Modal visible={open} transparent animationType="fade" onRequestClose={() => setOpen(false)}>
        <Pressable style={styles.backdrop} onPress={() => setOpen(false)}>
          <View style={styles.sheet}>
            <Text style={styles.title}>{label}</Text>
            <FlatList
              data={options}
              keyExtractor={o => String(o.value)}
              renderItem={({ item }) => (
                <Pressable accessibilityRole="button" accessibilityLabel={item.label} style={styles.option} onPress={() => choose(item)}>
                  <Text style={item.value === value ? styles.chosen : styles.value}>{item.label}</Text>
                </Pressable>
              )}
            />
          </View>
        </Pressable>
      </Modal>
    </Field>
  );
}

const styles = StyleSheet.create({
  field: { flexDirection: 'row', alignItems: 'center', justifyContent: 'space-between' },
  value: { ...typography.bodyMd, color: colors.onSurface },
  chosen: { ...typography.bodyMd, color: colors.primary },
  placeholder: { ...typography.bodyMd, color: colors.onSurfaceVariant },
  backdrop: { flex: 1, justifyContent: 'center', padding: spacing.marginMobile, backgroundColor: colors.inverseSurface + '66' },
  sheet: { maxHeight: '70%', backgroundColor: colors.surfaceContainerLowest, borderRadius: radius.xl, padding: spacing.md, gap: spacing.base },
  title: { ...typography.labelMd, color: colors.onSurface },
  option: { paddingVertical: spacing.sm },
});
