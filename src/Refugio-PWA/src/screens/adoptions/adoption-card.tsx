import { Link } from 'expo-router';
import { Pressable, StyleSheet, Text, View } from 'react-native';
import { ADOPTION_TYPE_LABELS } from '@shared/labels';
import type { AdoptionDto } from '@shared/types';
import { Icon } from '@/components/icon';
import { shortDate } from '@/dates';
import { colors, radius, spacing, typography } from '@/theme';

/** One kanban card: the applicant opens the adoption; a Manager advances or rejects it in place. */
export function AdoptionCard({ adoption, canAdvance, onAdvance, onReject }: {
  adoption: AdoptionDto;
  canAdvance: boolean;
  onAdvance: () => void;
  onReject: () => void;
}) {
  const foster = adoption.type === 'Foster';
  return (
    <View style={styles.card}>
      <View style={styles.top}>
        <Link href={`/adoptions/${adoption.id}`} style={styles.name} numberOfLines={1}
          accessibilityRole="link" accessibilityLabel={adoption.applicantName}>
          {adoption.applicantName}
        </Link>
        <Text style={[styles.type, foster ? styles.foster : styles.adoption]}>{ADOPTION_TYPE_LABELS[adoption.type]}</Text>
      </View>
      {adoption.dog ? (
        <View style={styles.dog}>
          <Icon name="pets" size={14} color={colors.onSurfaceVariant} />
          <Text style={styles.small}>{adoption.dog.name}</Text>
        </View>
      ) : null}
      <Text style={styles.small}>{shortDate(adoption.createdAt)}</Text>
      {canAdvance ? (
        <View style={styles.actions}>
          <Pressable accessibilityRole="button" accessibilityLabel="Avanzar" style={[styles.action, styles.advance]} onPress={onAdvance}>
            <Text style={[styles.actionLabel, { color: colors.primary }]}>Avanzar</Text>
          </Pressable>
          <Pressable accessibilityRole="button" accessibilityLabel="Rechazar" style={[styles.action, styles.reject]} onPress={onReject}>
            <Text style={[styles.actionLabel, { color: colors.error }]}>Rechazar</Text>
          </Pressable>
        </View>
      ) : null}
    </View>
  );
}

const styles = StyleSheet.create({
  card: {
    backgroundColor: colors.surfaceContainerLowest, borderRadius: radius.xl, borderWidth: 1,
    borderColor: colors.outlineVariant, padding: spacing.md, gap: spacing.xs,
  },
  top: { flexDirection: 'row', alignItems: 'center', justifyContent: 'space-between', gap: spacing.xs },
  name: { ...typography.labelMd, color: colors.onSurface, flexShrink: 1 },
  type: { ...typography.labelSm, borderRadius: radius.default, paddingHorizontal: spacing.xs, paddingVertical: 2 },
  foster: { color: colors.tertiary, backgroundColor: colors.tertiary + '1A' },
  adoption: { color: colors.secondary, backgroundColor: colors.secondary + '1A' },
  dog: { flexDirection: 'row', alignItems: 'center', gap: spacing.xs },
  small: { ...typography.labelSm, color: colors.onSurfaceVariant },
  actions: { flexDirection: 'row', gap: spacing.xs, marginTop: spacing.xs },
  action: { borderRadius: radius.default, paddingVertical: spacing.xs, paddingHorizontal: spacing.sm, alignItems: 'center' },
  advance: { flex: 1, backgroundColor: colors.primary + '1A' },
  reject: { backgroundColor: colors.error + '1A' },
  actionLabel: { ...typography.labelSm },
});
