/** The web's mandatory-field rules for medical records and medications, with its messages. */

export interface MedicalRecordRequired {
  vetName: string;
  diagnosis: string;
  treatment: string;
}

export interface MedicationRequired {
  name: string;
  dosage: string;
  frequency: string;
}

export function validateMedicalRecord(form: MedicalRecordRequired): string[] {
  const errors: string[] = [];
  if (!form.vetName.trim()) errors.push('El nombre del veterinario es obligatorio.');
  if (!form.diagnosis.trim()) errors.push('El diagnóstico es obligatorio.');
  if (!form.treatment.trim()) errors.push('El tratamiento es obligatorio.');
  return errors;
}

export function validateMedication(form: MedicationRequired): string[] {
  const errors: string[] = [];
  if (!form.name.trim()) errors.push('El nombre es obligatorio.');
  if (!form.dosage.trim()) errors.push('La dosis es obligatoria.');
  if (!form.frequency.trim()) errors.push('La frecuencia es obligatoria.');
  return errors;
}

/** An empty optional text or date goes to the API as null, as the web sends it. */
export const orNull = (value: string) => value.trim() || null;
