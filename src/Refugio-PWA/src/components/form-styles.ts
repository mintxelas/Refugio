import { StyleSheet } from 'react-native';
import { colors, radius, spacing, typography } from '@/theme';

/** The field, button and message look every PWA form shares (the web's INPUT, LBL and primary button). */
export const form = StyleSheet.create({
  card: {
    backgroundColor: colors.surfaceContainerLowest, borderRadius: radius.xl, borderWidth: 1,
    borderColor: colors.outlineVariant, padding: spacing.md, gap: spacing.base,
  },
  label: { ...typography.labelMd, color: colors.onSurface },
  input: {
    ...typography.bodyMd, color: colors.onSurface, backgroundColor: colors.surfaceContainer,
    borderWidth: 1, borderColor: colors.outlineVariant, borderRadius: radius.lg, padding: spacing.sm,
  },
  error: {
    ...typography.bodySm, color: colors.onErrorContainer, backgroundColor: colors.errorContainer,
    borderRadius: radius.lg, padding: spacing.sm,
  },
  success: {
    ...typography.bodySm, color: colors.primary, backgroundColor: colors.surfaceContainerLow,
    borderWidth: 1, borderColor: colors.primaryFixedDim, borderRadius: radius.lg, padding: spacing.sm,
  },
  button: {
    flexDirection: 'row', justifyContent: 'center', alignItems: 'center', gap: spacing.base,
    backgroundColor: colors.primary, borderRadius: radius.lg, padding: spacing.sm, marginTop: spacing.base,
  },
  busy: { opacity: 0.6 },
  buttonText: { ...typography.labelMd, color: colors.onPrimary },
});
