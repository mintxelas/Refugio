import { describe, it, expect, vi, afterEach } from 'vitest';
import { render, screen, fireEvent, cleanup, waitFor } from '@testing-library/react';
import { MemoryRouter, Route, Routes } from 'react-router-dom';
import { ExpenseEdit } from './ExpenseEdit';

vi.mock('../auth/AuthContext', () => ({ useAuth: () => ({ user: { role: 'Manager' } }) }));

const expense = {
  id: 6, description: 'Vet', amount: 121, date: '2025-04-15T00:00:00', category: 'Medical',
  notes: null, deletedAt: null, taxLines: [{ id: 1, ivaRate: 21, taxBase: 100, ivaAmount: 21 }],
};

function stubServer() {
  const puts: unknown[] = [];
  vi.stubGlobal('fetch', vi.fn(async (url: string, init?: RequestInit) => {
    if (url === '/api/antiforgery/token') return new Response('token');
    if (init?.method === 'PUT') { puts.push(JSON.parse(init.body as string)); return Response.json({}); }
    if (url === '/api/expenses/6') return Response.json(expense);
    if (url === '/api/expenses/6/photos') return Response.json([]);
    return new Response(null, { status: 404 });
  }));
  return puts;
}

describe('expense amount against its tax lines', () => {
  afterEach(() => { cleanup(); vi.unstubAllGlobals(); });

  it('is not sent when it differs from the sum of base and IVA', async () => {
    const puts = stubServer();
    const { container } = render(
      <MemoryRouter initialEntries={['/funds/expenses/6']}>
        <Routes><Route path="/funds/expenses/:id" element={<ExpenseEdit />} /><Route path="*" element={null} /></Routes>
      </MemoryRouter>);
    const amount = await waitFor(() => {
      const input = container.querySelector<HTMLInputElement>('input[type="number"][step="0.01"]');
      expect(input?.value).toBe('121');
      return input!;
    });

    fireEvent.change(amount, { target: { value: '100' } });
    fireEvent.click(screen.getByText('Guardar'));

    expect(await screen.findByText(/suma de base e IVA/)).toBeTruthy();
    expect(puts).toHaveLength(0);
  });
});
