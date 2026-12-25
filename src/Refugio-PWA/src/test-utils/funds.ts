import type { DonationDto, ExpenseDto, GoalDto } from '@shared/types';

export function donation(id: number, overrides: Partial<DonationDto> = {}): DonationDto {
  return {
    id, donorName: `Donante ${id}`, amount: 50, date: '2026-11-03T00:00:00', category: 'OneTime', notes: null,
    deletedAt: null, taxId: null, ...overrides,
  };
}

export function expense(id: number, overrides: Partial<ExpenseDto> = {}): ExpenseDto {
  return {
    id, description: `Gasto ${id}`, amount: 121, date: '2026-11-04T00:00:00', category: 'Food', notes: null,
    deletedAt: null, taxLines: [{ ivaRate: 21, taxBase: 100, ivaAmount: 21 }], ...overrides,
  };
}

export function goal(id: number, overrides: Partial<GoalDto> = {}): GoalDto {
  return {
    id, title: `Objetivo ${id}`, description: null, targetAmount: 1000, currentAmount: 250, deadline: null,
    createdAt: '2026-01-01T00:00:00', deletedAt: null, progressPercent: 25, ...overrides,
  };
}
