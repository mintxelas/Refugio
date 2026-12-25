import { TextField } from '@/components/fields';

export interface DateFieldProps {
  label: string;
  /** yyyy-MM-dd, the web's date input value. */
  value: string;
  onChange: (value: string) => void;
  max?: string;
  required?: boolean;
}

/** Native fallback (and tests): typed yyyy-MM-dd. The PWA uses date-field.web.tsx. */
export function DateField({ label, value, onChange, required }: DateFieldProps) {
  return <TextField label={label} value={value} onChange={onChange} required={required} placeholder="aaaa-mm-dd" />;
}
