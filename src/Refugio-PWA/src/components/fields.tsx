import type { ReactNode } from 'react';
import { StyleSheet, Text, TextInput, View, type TextInputProps } from 'react-native';
import { FilterChip } from '@/components/filter-chip';
import { form } from '@/components/form-styles';
import { spacing } from '@/theme';

/** A labelled block; the label marks a mandatory field with an asterisk, as the web does. */
export function Field({ label, required, children }: { label: string; required?: boolean; children: ReactNode }) {
  return (
    <View style={styles.field}>
      <Text style={form.label}>{required ? `${label} *` : label}</Text>
      {children}
    </View>
  );
}

interface TextFieldProps extends Omit<TextInputProps, 'value' | 'onChangeText' | 'onChange'> {
  label: string;
  value: string;
  onChange: (value: string) => void;
  required?: boolean;
}

export function TextField({ label, value, onChange, required, style, ...input }: TextFieldProps) {
  return (
    <Field label={label} required={required}>
      <TextInput accessibilityLabel={label} style={[form.input, style]} value={value} onChangeText={onChange} {...input} />
    </Field>
  );
}

/** Spanish phone keyboards type a decimal comma; the web's number input and parseFloat want a point. */
export const decimalText = (text: string) => text.replace(',', '.');

export function DecimalField(props: TextFieldProps) {
  return <TextField inputMode="decimal" {...props} onChange={text => props.onChange(decimalText(text))} />;
}

interface Choice<T extends string> {
  value: T;
  label: string;
}

/** One value out of a few, as pills: the phone version of the web's short selects. */
export function ChoiceField<T extends string>({ label, value, choices, onChange }: {
  label: string;
  value: T;
  choices: Choice<T>[];
  onChange: (value: T) => void;
}) {
  return (
    <Field label={label}>
      <View style={styles.choices} accessibilityRole="radiogroup" accessibilityLabel={label}>
        {choices.map(c => <FilterChip key={c.value} label={c.label} selected={c.value === value} onPress={() => onChange(c.value)} />)}
      </View>
    </Field>
  );
}

export function FormErrors({ errors }: { errors: string[] }) {
  return errors.map(e => <Text key={e} style={form.error}>{e}</Text>);
}

const styles = StyleSheet.create({
  field: { gap: spacing.xs },
  choices: { flexDirection: 'row', flexWrap: 'wrap', gap: spacing.xs },
});
