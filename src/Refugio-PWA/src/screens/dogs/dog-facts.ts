import type { DogDto } from '@shared/types';

/** Age as the web shows it: months under a year, whole years after. */
export const ageLabel = (ageMonths: number) => (ageMonths < 12 ? `${ageMonths}m` : `${Math.floor(ageMonths / 12)}a`);

export const genderLabel = (gender: string) => (gender === 'Male' ? 'Macho' : 'Hembra');

export const ageAndGender = (dog: DogDto) => `${ageLabel(dog.ageMonths)} · ${genderLabel(dog.gender)}`;
