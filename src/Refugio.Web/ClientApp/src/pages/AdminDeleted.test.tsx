import { describe, it, expect, vi, afterEach } from 'vitest';
import { render, screen, fireEvent, cleanup } from '@testing-library/react';
import { MemoryRouter } from 'react-router-dom';
import { AdminDeleted } from './AdminDeleted';
import { dogsApi } from '../api/dogs';
import { ApiError } from '../api/client';

const deletedRecord = {
  id: 7, dogId: 3, visitDate: '2026-01-10T00:00:00Z', vetName: 'Dr. Vet', diagnosis: 'Otitis',
  treatment: 'Drops', notes: null, nextVisitDate: null, deletedAt: '2026-02-01T00:00:00Z',
};

function stubServer(restoreStatus: number) {
  vi.stubGlobal('fetch', vi.fn(async (url: string) => {
    if (url === '/api/antiforgery/token') return new Response('token');
    if (url === '/api/medical/deleted') return Response.json([deletedRecord]);
    if (url === '/api/medical/7/restore') return new Response(null, { status: restoreStatus });
    return new Response(null, { status: 404 });
  }));
}

describe('restoring a medical record whose dog is deleted', () => {
  afterEach(() => { cleanup(); vi.unstubAllGlobals(); });

  it('restoreMedicalRecord rejects on 409', async () => {
    stubServer(409);
    await expect(dogsApi.restoreMedicalRecord(7)).rejects.toBeInstanceOf(ApiError);
  });

  it('keeps the row in AdminDeleted and shows an error', async () => {
    stubServer(409);
    render(<MemoryRouter initialEntries={['/admin/deleted?tab=medical']}><AdminDeleted /></MemoryRouter>);

    fireEvent.click(await screen.findByText('Restaurar'));

    expect(await screen.findByRole('alert')).toBeTruthy();
    expect(screen.getByText('Otitis')).toBeTruthy();
  });

  it('removes the row when the restore succeeds', async () => {
    stubServer(204);
    render(<MemoryRouter initialEntries={['/admin/deleted?tab=medical']}><AdminDeleted /></MemoryRouter>);

    fireEvent.click(await screen.findByText('Restaurar'));

    expect(await screen.findByText('No hay registros eliminados.')).toBeTruthy();
  });
});
