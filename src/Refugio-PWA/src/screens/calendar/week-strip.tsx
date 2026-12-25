import { Pressable, StyleSheet, Text, View } from 'react-native';
import { colors, radius, spacing, typography } from '@/theme';

export const longDay = (d: Date) => d.toLocaleDateString('es-ES', { weekday: 'long', day: 'numeric', month: 'long' });
const sameDay = (a: Date, b: Date) => a.toDateString() === b.toDateString();

/** The week's seven days as tabs: the phone version of the web's seven columns. A dot marks a day with events. */
export function WeekStrip({ days, selected, busy, onSelect }: {
  days: Date[];
  selected: Date;
  busy: (day: Date) => boolean;
  onSelect: (day: Date) => void;
}) {
  const today = new Date();
  return (
    <View style={styles.strip} accessibilityRole="tablist">
      {days.map(day => {
        const isSelected = sameDay(day, selected);
        const tint = isSelected ? colors.onPrimary : sameDay(day, today) ? colors.primary : colors.onSurface;
        return (
          <Pressable key={day.toDateString()} accessibilityRole="tab" accessibilityLabel={longDay(day)} aria-selected={isSelected}
            style={[styles.day, isSelected && styles.selected]} onPress={() => onSelect(day)}>
            <Text style={[styles.weekday, { color: tint }]}>{day.toLocaleDateString('es-ES', { weekday: 'short' })}</Text>
            <Text style={[styles.date, { color: tint }]}>{day.getDate()}</Text>
            <View style={[styles.dot, busy(day) && { backgroundColor: tint }]} />
          </Pressable>
        );
      })}
    </View>
  );
}

const styles = StyleSheet.create({
  strip: { flexDirection: 'row', gap: spacing.xs },
  day: { flex: 1, alignItems: 'center', paddingVertical: spacing.xs, borderRadius: radius.lg, backgroundColor: colors.surfaceContainerLowest },
  selected: { backgroundColor: colors.primary },
  weekday: { ...typography.labelSm },
  date: { ...typography.labelMd },
  dot: { width: 6, height: 6, borderRadius: 3, marginTop: 2 },
});
