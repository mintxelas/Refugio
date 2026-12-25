import type { CSSProperties } from 'react';
import { Field } from '@/components/fields';
import type { DateFieldProps } from '@/components/date-field';
import { colors, radius, spacing, typography } from '@/theme';

/** The browser's date input: the phone shows its own date picker, as the web SPA's form does. */
export function DateField({ label, value, onChange, max, required, withTime }: DateFieldProps) {
  return (
    <Field label={label} required={required}>
      <input type={withTime ? 'datetime-local' : 'date'} aria-label={label} value={value} max={max} onChange={e => onChange(e.target.value)} style={input} />
    </Field>
  );
}

// form.input as DOM styles: React DOM reads a bare lineHeight as a multiplier, so give it in px.
const input: CSSProperties = {
  fontFamily: typography.bodyMd.fontFamily,
  fontSize: typography.bodyMd.fontSize,
  lineHeight: `${typography.bodyMd.lineHeight}px`,
  color: colors.onSurface,
  backgroundColor: colors.surfaceContainer,
  border: `1px solid ${colors.outlineVariant}`,
  borderRadius: radius.lg,
  padding: spacing.sm,
  boxSizing: 'border-box',
  width: '100%',
  minHeight: 48,
};
