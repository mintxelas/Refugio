import type { MedicalRecordDto, MedicationDto } from '@shared/types';

export function record(id: number, overrides: Partial<MedicalRecordDto> = {}): MedicalRecordDto {
  return {
    id, dogId: 7, visitDate: '2026-03-02T00:00:00', vetName: 'Dra. Ruiz', diagnosis: 'Otitis', treatment: 'Gotas',
    notes: null, nextVisitDate: null, deletedAt: null, ...overrides,
  };
}

export function medication(id: number, overrides: Partial<MedicationDto> = {}): MedicationDto {
  return {
    id, dogId: 7, name: 'Otix', dosage: '2 gotas', frequency: 'Cada 12 h', startDate: '2026-03-02T00:00:00',
    endDate: null, isActive: true, deletedAt: null, ...overrides,
  };
}
