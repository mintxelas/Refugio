import type { DashboardStats, ShelterTaskDto } from '@shared/types';

export function stats(overrides: Partial<DashboardStats> = {}): DashboardStats {
  return { totalDogs: 23, newAdoptions: 2, urgentMeds: 3, goalsRaised: 400, goalsTarget: 1000, goalsPercent: 40, ...overrides };
}

export function task(id: number, overrides: Partial<ShelterTaskDto> = {}): ShelterTaskDto {
  return {
    id, title: `Tarea ${id}`, notes: null, dueDateTime: '2026-12-28T10:00:00', isCompleted: false,
    location: null, assignedVolunteerId: null, ...overrides,
  };
}
