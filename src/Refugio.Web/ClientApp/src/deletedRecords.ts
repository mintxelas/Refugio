import { adoptionsApi } from './api/adoptions';
import { dogsApi } from './api/dogs';
import { financeApi } from './api/finance';
import { volunteersApi } from './api/volunteers';
import { formatEuro } from './format';
import {
  ADOPTION_STATUS_LABELS, ADOPTION_TYPE_LABELS, DOG_STATUS_LABELS, DONATION_CATEGORY_LABELS, EXPENSE_CATEGORY_LABELS,
} from './labels';
import type {
  AdoptionDto, DogDto, DonationDto, ExpenseDto, GoalDto, MedicalRecordDto, MedicationDto, VolunteerDto,
} from './types';

export type DeletedTab = 'dogs' | 'medical' | 'medications' | 'adoptions' | 'donations' | 'expenses' | 'goals' | 'volunteers';

export interface DeletedRecord {
  id: number;
}

/** One tab of the Deleted Records screen: what it lists, how it shows a row, and what it can do with one. */
export interface DeletedKind<T extends DeletedRecord = DeletedRecord> {
  key: DeletedTab;
  label: string;
  /** The row's headings; the last is always Eliminado. */
  columns: string[];
  row: (item: T) => string[];
  load: () => Promise<T[]>;
  restore: (id: number) => Promise<void>;
  purge: (id: number) => Promise<void>;
  /** A Dependent of a deleted dog cannot come back before its dog. */
  canRestore?: (item: T) => boolean;
}

const deletedOn = (item: { deletedAt: string | null }) => new Date(item.deletedAt!).toLocaleDateString();
const kind = <T extends DeletedRecord>(k: DeletedKind<T>) => k as unknown as DeletedKind;
const dogIsLive = (item: { dog?: { deletedAt: string | null } | null }) => !item.dog?.deletedAt;

export const DELETED_KINDS: DeletedKind[] = [
  kind<DogDto>({
    key: 'dogs', label: 'Perros', columns: ['Nombre', 'Raza', 'Estado', 'Eliminado'],
    row: d => [d.name, d.breed, DOG_STATUS_LABELS[d.status], deletedOn(d)],
    load: dogsApi.getDeleted, restore: dogsApi.restore, purge: dogsApi.purge,
  }),
  kind<MedicalRecordDto>({
    key: 'medical', label: 'Historiales médicos', columns: ['Diagnóstico', 'Veterinario', 'Visita', 'Eliminado'],
    row: r => [r.diagnosis, r.vetName, new Date(r.visitDate).toLocaleDateString(), deletedOn(r)],
    load: dogsApi.getDeletedMedicalRecords, restore: dogsApi.restoreMedicalRecord, purge: dogsApi.purgeMedicalRecord,
    canRestore: dogIsLive,
  }),
  kind<MedicationDto>({
    key: 'medications', label: 'Medicamentos', columns: ['Nombre', 'Dosis', 'Frecuencia', 'Eliminado'],
    row: m => [m.name, m.dosage, m.frequency, deletedOn(m)],
    load: dogsApi.getDeletedMedications, restore: dogsApi.restoreMedication, purge: dogsApi.purgeMedication,
    canRestore: dogIsLive,
  }),
  kind<AdoptionDto>({
    key: 'adoptions', label: 'Adopciones', columns: ['Solicitante', 'Tipo', 'Estado', 'Eliminado'],
    row: a => [a.applicantName, ADOPTION_TYPE_LABELS[a.type], ADOPTION_STATUS_LABELS[a.status], deletedOn(a)],
    load: adoptionsApi.getDeleted, restore: adoptionsApi.restore, purge: adoptionsApi.purge,
  }),
  kind<DonationDto>({
    key: 'donations', label: 'Donaciones', columns: ['Donante', 'Importe', 'Categoría', 'Eliminado'],
    row: d => [d.donorName, formatEuro(d.amount), DONATION_CATEGORY_LABELS[d.category], deletedOn(d)],
    load: financeApi.getDeletedDonations, restore: financeApi.restoreDonation, purge: financeApi.purgeDonation,
  }),
  kind<ExpenseDto>({
    key: 'expenses', label: 'Gastos', columns: ['Descripción', 'Importe', 'Categoría', 'Eliminado'],
    row: e => [e.description, formatEuro(e.amount), EXPENSE_CATEGORY_LABELS[e.category], deletedOn(e)],
    load: financeApi.getDeletedExpenses, restore: financeApi.restoreExpense, purge: financeApi.purgeExpense,
  }),
  kind<GoalDto>({
    key: 'goals', label: 'Objetivos', columns: ['Título', 'Objetivo', 'Actual', 'Eliminado'],
    row: g => [g.title, formatEuro(g.targetAmount), formatEuro(g.currentAmount), deletedOn(g)],
    load: financeApi.getDeletedGoals, restore: financeApi.restoreGoal, purge: financeApi.purgeGoal,
  }),
  kind<VolunteerDto>({
    key: 'volunteers', label: 'Voluntarios', columns: ['Nombre', 'Rol', 'Email', 'Eliminado'],
    row: v => [v.name, v.role, v.email, deletedOn(v)],
    load: volunteersApi.getDeleted, restore: volunteersApi.restore, purge: volunteersApi.purge,
  }),
];

export const deletedKind = (tab: string | null | undefined) => DELETED_KINDS.find(k => k.key === tab) ?? DELETED_KINDS[0];
