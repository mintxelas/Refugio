import type { DogDto, Page } from '@shared/types';

export function dog(id: number, overrides: Partial<DogDto> = {}): DogDto {
  return {
    id, name: `Perro ${id}`, breed: 'Mestizo', ageMonths: 30, gender: 'Male', status: 'Available',
    photoUrl: null, traits: null, notes: null, arrivalDate: '2026-01-10T00:00:00', weightKg: 12,
    deletedAt: null, ...overrides,
  };
}

export function page(items: DogDto[], pageNumber: number, totalCount: number, pageSize = 20): Page<DogDto> {
  return { items, pageNumber, totalCount, pageSize };
}

export const range = (from: number, count: number) => Array.from({ length: count }, (_, i) => dog(from + i));
