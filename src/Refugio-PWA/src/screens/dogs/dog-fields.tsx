import { DOG_STATUS_LABELS } from '@shared/labels';
import type { DogStatus } from '@shared/types';
import { DateField } from '@/components/date-field';
import { ChoiceField, DecimalField, TextField } from '@/components/fields';

/** The web's dog form state: text as typed, parsed on submit. */
export interface DogForm {
  name: string;
  breed: string;
  ageMonths: string;
  gender: string;
  weightKg: string;
  traits: string;
  notes: string;
  arrivalDate: string;
}

const genders = [{ value: 'Male', label: 'Macho' }, { value: 'Female', label: 'Hembra' }];
const statuses = (Object.keys(DOG_STATUS_LABELS) as DogStatus[]).map(s => ({ value: s, label: DOG_STATUS_LABELS[s] }));

export function DogFields<F extends DogForm>({ form, set, maxArrival }: {
  form: F;
  set: (field: keyof F, value: string) => void;
  maxArrival?: string;
}) {
  return (
    <>
      <TextField label="Nombre" required value={form.name} onChange={v => set('name', v)} placeholder="Nombre del perro" />
      <TextField label="Raza" required value={form.breed} onChange={v => set('breed', v)} placeholder="Raza" />
      <TextField label="Edad (meses)" required inputMode="numeric" value={form.ageMonths} onChange={v => set('ageMonths', v)} placeholder="0" />
      <ChoiceField label="Sexo" value={form.gender} choices={genders} onChange={v => set('gender', v)} />
      <DecimalField label="Peso (kg)" required value={form.weightKg} onChange={v => set('weightKg', v)} placeholder="0.0" />
      <DateField label="Fecha de entrada" required value={form.arrivalDate} onChange={v => set('arrivalDate', v)} max={maxArrival} />
      <TextField label="Características" value={form.traits} onChange={v => set('traits', v)} placeholder="Sociable, bueno con niños..." />
      <TextField label="Notas" multiline numberOfLines={3} value={form.notes} onChange={v => set('notes', v)} placeholder="Notas adicionales..." />
    </>
  );
}

export function StatusField({ value, onChange }: { value: DogStatus; onChange: (value: DogStatus) => void }) {
  return <ChoiceField label="Estado" value={value} choices={statuses} onChange={onChange} />;
}

/** The request body fields both the check in and the edit send. */
export const dogBody = (form: DogForm) => ({
  name: form.name.trim(),
  breed: form.breed.trim(),
  ageMonths: parseInt(form.ageMonths, 10),
  gender: form.gender,
  weightKg: parseFloat(form.weightKg),
  traits: form.traits.trim() || null,
  notes: form.notes.trim() || null,
  arrivalDate: form.arrivalDate,
});
