import { describe, it, expect, vi, afterEach } from 'vitest';
import { render, screen, cleanup } from '@testing-library/react';
import { MemoryRouter } from 'react-router-dom';
import { Funds } from './Funds';
import { Home } from './Home';

vi.mock('../auth/AuthContext', () => ({
  useAuth: () => ({ user: { id: 1, name: 'Elena', email: 'e@x.org', role: 'Manager' } }),
}));

// The server owns the percentage; the figures below are chosen so a client calculation would differ.
describe('goal progress comes from the server', () => {
  afterEach(() => { cleanup(); vi.unstubAllGlobals(); });

  it('Funds shows the goal percent it was given', async () => {
    vi.stubGlobal('fetch', vi.fn(async (url: string) => url === '/api/goals'
      ? Response.json([{
        id: 1, title: 'Roof', description: null, targetAmount: 100, currentAmount: 1,
        deadline: null, createdAt: '2026-01-01T00:00:00', deletedAt: null, progressPercent: 40,
      }])
      : new Response(null, { status: 404 })));

    render(<MemoryRouter initialEntries={['/funds?tab=goals']}><Funds /></MemoryRouter>);

    expect(await screen.findByText(/^40% de/)).toBeTruthy();
  });

  it('Home shows the dashboard percent it was given', async () => {
    vi.stubGlobal('fetch', vi.fn(async (url: string) => {
      if (url === '/api/dashboard') return Response.json({
        totalDogs: 1, newAdoptions: 0, urgentMeds: 0, goalsRaised: 1, goalsTarget: 100, goalsPercent: 40,
      });
      return url.startsWith('/api/') ? Response.json([]) : new Response(null, { status: 404 });
    }));

    render(<MemoryRouter><Home /></MemoryRouter>);

    expect(await screen.findByText(/^40% de/)).toBeTruthy();
  });
});
