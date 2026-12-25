import type { ShelterEventDto } from '@shared/types';

export function shelterEvent(id: number, overrides: Partial<ShelterEventDto> = {}): ShelterEventDto {
  return {
    id, title: `Evento ${id}`, startDateTime: '2026-12-07T10:00:00', endDateTime: '2026-12-07T11:00:00',
    location: null, description: null, eventType: 'General', assignedVolunteers: null, ...overrides,
  };
}
