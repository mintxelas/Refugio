import type { ReactNode } from 'react';
import { ScrollView, StyleSheet } from 'react-native';
import { FormErrors } from '@/components/fields';
import { PrimaryButton } from '@/components/primary-button';
import { colors, spacing } from '@/theme';

/** A plain form screen: errors, fields, then Guardar. */
export function EditPage({ errors, saving, onSave, children, after }: {
  errors: string[];
  saving: boolean;
  onSave: () => void;
  children: ReactNode;
  /** Shown under Guardar, as an expense's receipts or an event's Eliminar. */
  after?: ReactNode;
}) {
  return (
    <ScrollView style={styles.page} contentContainerStyle={styles.content} keyboardShouldPersistTaps="handled">
      <FormErrors errors={errors} />
      {children}
      <PrimaryButton label="Guardar" busy={saving} onPress={onSave} />
      {after}
    </ScrollView>
  );
}

const styles = StyleSheet.create({
  page: { flex: 1, backgroundColor: colors.background },
  content: { padding: spacing.marginMobile, gap: spacing.sm },
});
