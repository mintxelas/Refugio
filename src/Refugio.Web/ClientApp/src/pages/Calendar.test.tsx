import { describe, it, expect, vi, afterEach, beforeAll } from 'vitest';
import { render, screen, cleanup, waitFor } from '@testing-library/react';
import { MemoryRouter } from 'react-router-dom';
import { Calendar } from './Calendar';

vi.mock('../auth/AuthContext', () => ({
  useAuth: () => ({ user: { id: 1, name: 'Elena', email: 'e@x.org', role: 'Manager' } }),
}));

describe('Calendar range', () => {
  beforeAll(() => { vi.stubEnv('TZ', 'Europe/Madrid'); });
  afterEach(() => { cleanup(); vi.unstubAllGlobals(); });

  it('asks for the week in local wall-clock bounds', async () => {
    const urls: string[] = [];
    vi.stubGlobal('fetch', vi.fn(async (url: string) => {
      urls.push(url);
      return Response.json([]);
    }));

    render(<MemoryRouter initialEntries={['/calendar?week=2026-12-07']}><Calendar /></MemoryRouter>);
    await waitFor(() => expect(urls.some(u => u.startsWith('/api/events'))).toBe(true));

    const query = new URLSearchParams(urls.find(u => u.startsWith('/api/events'))!.split('?')[1]);
    expect(query.get('from')).toBe('2026-12-07T00:00:00');
    expect(query.get('to')).toBe('2026-12-14T00:00:00');
  });
});
