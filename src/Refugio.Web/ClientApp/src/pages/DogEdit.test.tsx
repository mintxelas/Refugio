import { describe, it, expect, vi, afterEach } from 'vitest';
import { render, screen, fireEvent, cleanup } from '@testing-library/react';
import { MemoryRouter, Route, Routes } from 'react-router-dom';
import { DogEdit } from './DogEdit';

vi.mock('../auth/AuthContext', () => ({
  useAuth: () => ({ user: { id: 1, name: 'Elena', email: 'e@x.org', role: 'Manager' } }),
}));

const dog = {
  id: 5, name: 'Rex', breed: 'Mix', ageMonths: 12, gender: 'Male', status: 'Available', photoUrl: null,
  traits: null, notes: null, arrivalDate: '2025-04-15T00:00:00', weightKg: 10, deletedAt: null,
};

const detail = 'Dog 5 still has adoptions, medical records or medications. Delete them first.';

describe('deleting a dog that still has dependents', () => {
  afterEach(() => { cleanup(); vi.unstubAllGlobals(); });

  it('shows the reason the server gave and stays on the page', async () => {
    vi.stubGlobal('confirm', () => true);
    vi.stubGlobal('fetch', vi.fn(async (url: string, init?: RequestInit) => {
      if (url === '/api/antiforgery/token') return new Response('token');
      if (url === '/api/dogs/5' && init?.method === 'DELETE')
        return new Response(JSON.stringify({ status: 409, detail }), { status: 409 });
      if (url === '/api/dogs/5') return Response.json(dog);
      if (url === '/api/dogs/5/photos') return Response.json([]);
      return new Response(null, { status: 404 });
    }));
    render(
      <MemoryRouter initialEntries={['/dogs/5/edit']}>
        <Routes>
          <Route path="/dogs/:id/edit" element={<DogEdit />} />
          <Route path="/dogs" element={<p>Catálogo</p>} />
        </Routes>
      </MemoryRouter>);

    fireEvent.click(await screen.findByRole('button', { name: /Eliminar/ }));

    expect(await screen.findByText(new RegExp(detail))).toBeTruthy();
    expect(screen.queryByText('Catálogo')).toBeNull();
  });
});
