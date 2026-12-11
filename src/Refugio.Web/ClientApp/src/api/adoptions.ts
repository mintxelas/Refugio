import { api, qs } from './client';
import type { AdoptionDto, Page, AdoptionStatus, AdoptionType, FeePaymentMethod } from '../types';

export const adoptionsApi = {
  list: (status?: AdoptionStatus) =>
    api.get<AdoptionDto[]>(`/api/adoptions${qs({ status })}`),

  paged: (status?: AdoptionStatus, page = 1, pageSize = 25) =>
    api.get<Page<AdoptionDto>>(`/api/adoptions/paged${qs({ status, page, pageSize })}`),

  get: (id: number) => api.get<AdoptionDto>(`/api/adoptions/${id}`),

  create: (body: {
    dogId: number; applicantName: string; applicantEmail?: string | null;
    applicantPhone?: string | null; type: AdoptionType; notes?: string | null;
    preAdoptionDate?: string | null; adoptionDate?: string | null;
    preAdoptionFeeCharged?: boolean; adoptionFeeCharged?: boolean;
    preAdoptionFeePaymentMethod?: FeePaymentMethod | null; adoptionFeePaymentMethod?: FeePaymentMethod | null;
  }) => api.post<AdoptionDto>('/api/adoptions', body),

  update: (id: number, body: {
    applicantName: string; applicantEmail?: string | null; applicantPhone?: string | null;
    type: AdoptionType; status: AdoptionStatus; notes?: string | null;
    preAdoptionDate?: string | null; adoptionDate?: string | null;
    preAdoptionFeeCharged?: boolean; adoptionFeeCharged?: boolean;
    preAdoptionFeePaymentMethod?: FeePaymentMethod | null; adoptionFeePaymentMethod?: FeePaymentMethod | null;
  }) => api.put<AdoptionDto>(`/api/adoptions/${id}`, body),

  /** The server moves the adoption to the next pipeline status and answers with it. */
  advance: (id: number) => api.post<AdoptionDto>(`/api/adoptions/${id}/advance`),

  updateStatus: (id: number, newStatus: AdoptionStatus) =>
    api.put<AdoptionDto>(`/api/adoptions/${id}/status`, { id, newStatus, notes: null }),

  delete: (id: number) => api.del(`/api/adoptions/${id}`),

  getDeleted: () => api.get<AdoptionDto[]>('/api/adoptions/deleted'),
  restore: (id: number) => api.post<void>(`/api/adoptions/${id}/restore`),
  purge: (id: number) => api.post<void>(`/api/adoptions/${id}/purge`),
};
