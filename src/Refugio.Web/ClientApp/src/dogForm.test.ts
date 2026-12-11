import { describe, expect, it } from 'vitest';
import { validateDogForm } from './dogForm';

const valid = { name: 'Rex', breed: 'Mix', ageMonths: '12', weightKg: '10', arrivalDate: '2026-01-01' };

describe('validateDogForm', () => {
  it('accepts a complete form', () => {
    expect(validateDogForm(valid)).toEqual([]);
  });

  it('rejects a negative age', () => {
    expect(validateDogForm({ ...valid, ageMonths: '-1' })).toEqual(['La edad debe ser un número no negativo.']);
  });

  it('rejects missing required fields', () => {
    const errors = validateDogForm({ name: ' ', breed: '', ageMonths: '', weightKg: '0', arrivalDate: '' });
    expect(errors).toHaveLength(5);
  });
});
