import { TextField } from '@/components/fields';

export interface DateFieldProps {
  label: string;
  /** yyyy-MM-dd, the web's date input value; yyyy-MM-ddTHH:mm with withTime, as datetime-local. */
  value: string;
  withTime?: boolean;
  onChange: (value: string) => void;
  max?: string;
  required?: boolean;
}

/** Native fallback (and tests): typed yyyy-MM-dd. The PWA uses date-field.web.tsx. */
export function DateField({ label, value, onChange, required, withTime }: DateFieldProps) {
  const placeholder = withTime ? 'aaaa-mm-ddThh:mm' : 'aaaa-mm-dd';
  return <TextField label={label} value={value} onChange={onChange} required={required} placeholder={placeholder} />;
}
