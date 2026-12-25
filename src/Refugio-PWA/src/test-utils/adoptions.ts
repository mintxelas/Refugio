import type { AdoptionDto } from '@shared/types';
import { dog } from '@/test-utils/dogs';

export function adoption(id: number, overrides: Partial<AdoptionDto> = {}): AdoptionDto {
  return {
    id, dogId: 7, applicantName: `Solicitante ${id}`, applicantEmail: null, applicantPhone: null,
    type: 'Adoption', status: 'Applied', notes: null, preAdoptionDate: null, adoptionDate: null,
    preAdoptionFeeCharged: false, adoptionFeeCharged: false, preAdoptionFeePaymentMethod: null,
    adoptionFeePaymentMethod: null, createdAt: '2026-11-03T10:00:00', updatedAt: null, deletedAt: null,
    dog: dog(7, { name: 'Rex' }), ...overrides,
  };
}
