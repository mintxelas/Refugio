export interface DogFormValues {
  name: string;
  breed: string;
  ageMonths: string;
  weightKg: string;
  arrivalDate: string;
}

export function validateDogForm(form: DogFormValues): string[] {
  const errors: string[] = [];
  if (!form.name.trim()) errors.push('El nombre es obligatorio.');
  if (!form.breed.trim()) errors.push('La raza es obligatoria.');
  const age = parseInt(form.ageMonths, 10);
  if (isNaN(age) || age < 0) errors.push('La edad debe ser un número no negativo.');
  const weight = parseFloat(form.weightKg);
  if (isNaN(weight) || weight <= 0) errors.push('El peso debe ser mayor que 0.');
  if (!form.arrivalDate) errors.push('La fecha de entrada es obligatoria.');
  return errors;
}
