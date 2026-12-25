import { describe, it, expect, vi, afterEach } from 'vitest';
import { render, screen, fireEvent, cleanup } from '@testing-library/react';
import { MemoryRouter } from 'react-router-dom';
import { AdminDeleted } from './AdminDeleted';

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

describe('AdminDeleted rows', () => {
  afterEach(() => { cleanup(); vi.unstubAllGlobals(); });

  const deletedDog = {
    id: 3, name: 'Rex', breed: 'Mix', status: 'Available', deletedAt: '2026-01-30T00:00:00Z',
  };

  function stubLists(lists: Record<string, unknown>) {
    vi.stubGlobal('fetch', vi.fn(async (url: string) =>
      url in lists ? Response.json(lists[url]) : new Response(null, { status: 404 })));
  }

  it('offers no restore for a medical record whose dog is deleted', async () => {
    stubLists({ '/api/medical/deleted': [{ ...deletedRecord, dog: deletedDog }] });
    render(<MemoryRouter initialEntries={['/admin/deleted?tab=medical']}><AdminDeleted /></MemoryRouter>);

    await screen.findByText('Otitis');

    expect(screen.queryByText('Restaurar')).toBeNull();
    expect(screen.getByText('Purgar')).toBeTruthy();
  });

  it('shows adoption type and status in Spanish', async () => {
    stubLists({ '/api/adoptions/deleted': [{
      id: 9, dogId: 3, applicantName: 'Ana', type: 'Adoption', status: 'Applied', deletedAt: '2026-02-01T00:00:00Z',
    }] });
    render(<MemoryRouter initialEntries={['/admin/deleted?tab=adoptions']}><AdminDeleted /></MemoryRouter>);

    expect(await screen.findByText('Adopción')).toBeTruthy();
    expect(screen.queryByText('Adoption')).toBeNull();
  });

  it('shows amounts in euros', async () => {
    stubLists({ '/api/donations/deleted': [{
      id: 4, donorName: 'Luis', amount: 1234.5, category: 'OneTime', deletedAt: '2026-02-01T00:00:00Z',
    }] });
    render(<MemoryRouter initialEntries={['/admin/deleted?tab=donations']}><AdminDeleted /></MemoryRouter>);

    expect(await screen.findByText(/1234,50/)).toBeTruthy();
  });
});

describe('switching tabs', () => {
  afterEach(() => { cleanup(); vi.unstubAllGlobals(); });

  it('drops the answer of a tab left before it came', async () => {
    let answerDogs: (r: Response) => void = () => {};
    vi.stubGlobal('fetch', vi.fn((url: string) => {
      if (url === '/api/dogs/deleted') return new Promise<Response>(resolve => { answerDogs = resolve; });
      if (url === '/api/donations/deleted') return Promise.resolve(Response.json([]));
      return Promise.resolve(new Response(null, { status: 404 }));
    }));
    render(<MemoryRouter initialEntries={['/admin/deleted']}><AdminDeleted /></MemoryRouter>);

    fireEvent.click(screen.getByText('Donaciones'));
    expect(await screen.findByText('No hay registros eliminados.')).toBeTruthy();
    answerDogs(Response.json([{ id: 3, name: 'Rex', breed: 'Mix', status: 'Available', deletedAt: '2026-01-30T00:00:00Z' }]));

    await new Promise(r => setTimeout(r, 20));
    expect(screen.getByText('No hay registros eliminados.')).toBeTruthy();
  });
});
