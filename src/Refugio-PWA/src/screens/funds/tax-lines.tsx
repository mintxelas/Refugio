import { Pressable, StyleSheet, Text, TextInput, View } from 'react-native';
import type { TaxLineInput } from '@shared/taxLines';
import { decimalText } from '@/components/fields';
import { form } from '@/components/form-styles';
import { Icon } from '@/components/icon';
import { colors, spacing, typography } from '@/theme';

export const maxTaxLines = 5;
export const emptyTaxLine = (): TaxLineInput => ({ ivaRate: '', taxBase: '', ivaAmount: '' });

const columns: { field: keyof TaxLineInput; label: string; placeholder: string }[] = [
  { field: 'ivaRate', label: 'IVA %', placeholder: '21' },
  { field: 'taxBase', label: 'Base', placeholder: '0.00' },
  { field: 'ivaAmount', label: 'Importe IVA', placeholder: '0.00' },
];

/** The web's Desglose IVA table: up to five lines of rate, base and IVA amount. */
export function TaxLines({ lines, errors, onChange }: {
  lines: TaxLineInput[];
  errors: (string | null)[];
  onChange: (lines: TaxLineInput[]) => void;
}) {
  const setCell = (i: number, field: keyof TaxLineInput, text: string) =>
    onChange(lines.map((l, idx) => (idx === i ? { ...l, [field]: decimalText(text) } : l)));
  const canAdd = lines.length < maxTaxLines;
  const canRemove = lines.length > 1;

  return (
    <View style={styles.box}>
      <View style={styles.titleRow}>
        <Text style={form.label}>Desglose IVA *</Text>
        <Pressable accessibilityRole="button" accessibilityLabel="Añadir línea" disabled={!canAdd} hitSlop={8}
          onPress={() => onChange([...lines, emptyTaxLine()])}>
          <Text style={[styles.add, !canAdd && styles.disabled]}>+ Añadir línea</Text>
        </Pressable>
      </View>
      <View style={styles.row}>
        {columns.map(c => <Text key={c.field} style={styles.header}>{c.label}</Text>)}
        <View style={styles.remove} />
      </View>
      {lines.map((line, i) => (
        <View key={i} style={styles.row}>
          {columns.map(c => (
            <TextInput key={c.field} accessibilityLabel={`${c.label} línea ${i + 1}`} inputMode="decimal"
              placeholder={c.placeholder} style={[form.input, styles.cell]} value={line[c.field]}
              onChangeText={text => setCell(i, c.field, text)} />
          ))}
          <Pressable accessibilityRole="button" accessibilityLabel={`Eliminar línea ${i + 1}`} disabled={!canRemove}
            style={styles.remove} onPress={() => onChange(lines.filter((_, idx) => idx !== i))}>
            <Icon name="close" size={18} color={canRemove ? colors.error : colors.outlineVariant} />
          </Pressable>
        </View>
      ))}
      {errors.map((e, i) => (e ? <Text key={i} style={styles.error}>{`Fila ${i + 1}: ${e}`}</Text> : null))}
    </View>
  );
}

const styles = StyleSheet.create({
  box: { gap: spacing.xs },
  titleRow: { flexDirection: 'row', justifyContent: 'space-between', alignItems: 'center' },
  add: { ...typography.labelSm, color: colors.primary },
  disabled: { color: colors.onSurfaceVariant },
  row: { flexDirection: 'row', alignItems: 'center', gap: spacing.xs },
  header: { ...typography.labelSm, color: colors.onSurfaceVariant, flex: 1 },
  cell: { flex: 1, minWidth: 0, paddingHorizontal: spacing.xs },
  remove: { width: 28, alignItems: 'center' },
  error: { ...typography.bodySm, color: colors.error },
});
