import type { VolunteerDto } from '@shared/types';

export function volunteerRow(id: number, overrides: Partial<VolunteerDto> = {}): VolunteerDto {
  return {
    id, name: `Voluntario ${id}`, email: `v${id}@example.org`, phone: null, role: 'Volunteer', status: 'Active',
    joinDate: '2026-03-02T00:00:00', notes: null, canLogin: false, preferredLanguage: null, deletedAt: null, ...overrides,
  };
}
