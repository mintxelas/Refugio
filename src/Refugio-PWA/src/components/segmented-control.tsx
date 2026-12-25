import { Pressable, StyleSheet, Text, View } from 'react-native';
import { colors, radius, spacing, typography } from '@/theme';

interface Segment<T> {
  value: T;
  label: string;
}

/** The web's tab row as a phone segmented control: one segment selected at a time. */
export function SegmentedControl<T extends string>({ segments, value, onChange }: {
  segments: Segment<T>[];
  value: T;
  onChange: (value: T) => void;
}) {
  return (
    <View style={styles.bar} accessibilityRole="tablist">
      {segments.map(s => {
        const selected = s.value === value;
        return (
          <Pressable key={s.value} accessibilityRole="tab" accessibilityLabel={s.label} aria-selected={selected}
            style={[styles.segment, selected && styles.selected]} onPress={() => onChange(s.value)}>
            <Text style={[styles.label, selected && styles.selectedLabel]} numberOfLines={1}>{s.label}</Text>
          </Pressable>
        );
      })}
    </View>
  );
}

const styles = StyleSheet.create({
  bar: { flexDirection: 'row', backgroundColor: colors.surfaceContainer, borderRadius: radius.lg, padding: 2 },
  segment: { flex: 1, alignItems: 'center', paddingVertical: spacing.base, borderRadius: radius.lg - 2 },
  selected: { backgroundColor: colors.surfaceContainerLowest },
  label: { ...typography.labelSm, color: colors.onSurfaceVariant },
  selectedLabel: { color: colors.primary },
});
