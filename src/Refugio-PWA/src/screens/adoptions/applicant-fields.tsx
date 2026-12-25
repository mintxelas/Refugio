import { ADOPTION_TYPE_LABELS } from '@shared/labels';
import type { AdoptionType } from '@shared/types';
import { ChoiceField, TextField } from '@/components/fields';

export interface Applicant {
  applicantName: string;
  applicantEmail: string;
  applicantPhone: string;
  type: AdoptionType;
}

const types = (Object.keys(ADOPTION_TYPE_LABELS) as AdoptionType[]).map(t => ({ value: t, label: ADOPTION_TYPE_LABELS[t] }));

/** Who applies and for what: the fields the new application and the edit share. */
export function ApplicantFields({ form, onChange }: { form: Applicant; onChange: (changes: Partial<Applicant>) => void }) {
  return (
    <>
      <TextField label="Nombre del solicitante" required value={form.applicantName} onChange={applicantName => onChange({ applicantName })} />
      <TextField label="Email" inputMode="email" autoCapitalize="none" value={form.applicantEmail} onChange={applicantEmail => onChange({ applicantEmail })} />
      <TextField label="Teléfono" inputMode="tel" value={form.applicantPhone} onChange={applicantPhone => onChange({ applicantPhone })} />
      <ChoiceField label="Tipo" value={form.type} choices={types} onChange={type => onChange({ type })} />
    </>
  );
}

export const applicantErrors = (form: Applicant) =>
  form.applicantName.trim() ? [] : ['El nombre del solicitante es obligatorio.'];

/** The applicant as the API takes it: trimmed, with an empty contact as null. */
export const applicantBody = (form: Applicant) => ({
  applicantName: form.applicantName.trim(),
  applicantEmail: form.applicantEmail.trim() || null,
  applicantPhone: form.applicantPhone.trim() || null,
  type: form.type,
});
