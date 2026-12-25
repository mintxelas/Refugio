import { StyleSheet, Text } from 'react-native';
import { DOG_STATUS_LABELS } from '@shared/labels';
import type { DogStatus } from '@shared/types';
import { colors, radius, spacing, typography } from '@/theme';

/** The web's StatusChip colours: the text colour, and the same colour at 10 % behind it. */
const dogColors: Record<DogStatus, string> = {
  Available: colors.primary,
  Adopted: colors.secondary,
  Foster: colors.tertiary,
  Medical: colors.error,
  Quarantine: colors.onSurfaceVariant,
};

export function DogStatusChip({ status }: { status: DogStatus }) {
  const color = dogColors[status];
  return <Text style={[styles.chip, { color, backgroundColor: `${color}1A` }]}>{DOG_STATUS_LABELS[status]}</Text>;
}

const styles = StyleSheet.create({
  chip: {
    ...typography.labelSm, alignSelf: 'flex-start', overflow: 'hidden',
    paddingHorizontal: spacing.sm, paddingVertical: spacing.xs, borderRadius: radius.full,
  },
});
