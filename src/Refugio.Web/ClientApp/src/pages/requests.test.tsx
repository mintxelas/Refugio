import { describe, it, expect, vi, afterEach } from 'vitest';
import { render, screen, fireEvent, cleanup, waitFor } from '@testing-library/react';
import { MemoryRouter, Route, Routes } from 'react-router-dom';
import { DogDetail } from './DogDetail';
import { AdoptionEdit } from './AdoptionEdit';
import { Adoptions } from './Adoptions';
import { ADOPTION_STATUS_LABELS } from '../labels';

vi.mock('../auth/AuthContext', () => ({
  useAuth: () => ({ user: { id: 1, name: 'Elena', email: 'e@x.org', role: 'Manager' } }),
}));

const dog = {
  id: 5, name: 'Rex', breed: 'Mix', ageMonths: 12, gender: 'Male', status: 'Available', photoUrl: null,
  traits: null, notes: null, arrivalDate: '2025-04-15T00:00:00', weightKg: 10, deletedAt: null,
  medicalRecords: [], medications: [],
};

const adoption = {
  id: 7, dogId: 5, dog, applicantName: 'Ana', applicantEmail: null, applicantPhone: null,
  type: 'Adoption', status: 'Applied', notes: null, createdAt: '2025-04-15T00:00:00', updatedAt: null,
  deletedAt: null, preAdoptionDate: null, adoptionDate: null, preAdoptionFeeCharged: false,
  adoptionFeeCharged: false, preAdoptionFeePaymentMethod: null, adoptionFeePaymentMethod: null,
};

function stubServer(requested: string[], answers: Record<string, unknown>) {
  vi.stubGlobal('fetch', vi.fn(async (url: string, init?: RequestInit) => {
    requested.push(`${init?.method ?? 'GET'} ${url}`);
    if (url === '/api/antiforgery/token') return new Response('token');
    return url in answers ? Response.json(answers[url]) : new Response(null, { status: 404 });
  }));
}

function renderAt(path: string, route: string, element: React.ReactNode) {
  render(<MemoryRouter initialEntries={[path]}><Routes><Route path={route} element={element} /></Routes></MemoryRouter>);
}

describe('page requests', () => {
  afterEach(() => { cleanup(); vi.unstubAllGlobals(); });

  it('DogDetail reads the dog and its photos, nothing else', async () => {
    const requested: string[] = [];
    stubServer(requested, { '/api/dogs/5': dog, '/api/dogs/5/photos': [] });

    renderAt('/dogs/5', '/dogs/:id', <DogDetail />);
    await screen.findAllByRole('heading', { name: 'Rex' });

    expect(requested.sort()).toEqual(['GET /api/dogs/5', 'GET /api/dogs/5/photos']);
  });

  it('AdoptionEdit reads the adoption only', async () => {
    const requested: string[] = [];
    stubServer(requested, { '/api/adoptions/7': adoption });

    renderAt('/adoptions/7', '/adoptions/:id', <AdoptionEdit />);
    await screen.findByRole('heading', { name: 'Editar Adopción' });

    expect(requested).toEqual(['GET /api/adoptions/7']);
  });
});

describe('advancing an adoption', () => {
  afterEach(() => { cleanup(); vi.unstubAllGlobals(); });

  it('moves the card to the column the server answers with', async () => {
    const requested: string[] = [];
    stubServer(requested, { '/api/adoptions': [adoption], '/api/dogs': [dog] });
    vi.stubGlobal('fetch', vi.fn(async (url: string, init?: RequestInit) => {
      requested.push(`${init?.method ?? 'GET'} ${url}`);
      if (url === '/api/antiforgery/token') return new Response('token');
      if (url === '/api/adoptions') return Response.json([adoption]);
      if (url === '/api/dogs') return Response.json([dog]);
      if (url === '/api/adoptions/7/advance') return Response.json({ ...adoption, dog: null, status: 'HomeCheck' });
      return new Response(null, { status: 404 });
    }));

    renderAt('/adoptions', '/adoptions', <Adoptions />);
    fireEvent.click(await screen.findByRole('button', { name: 'Avanzar' }));

    const column = (label: string) => screen.getByText(label).closest('div.flex-shrink-0') as HTMLElement;
    await waitFor(() => expect(column(ADOPTION_STATUS_LABELS.HomeCheck).textContent).toContain('Ana'));
    expect(column(ADOPTION_STATUS_LABELS.Applied).textContent).not.toContain('Ana');
    expect(requested).toContain('POST /api/adoptions/7/advance');
  });
});
