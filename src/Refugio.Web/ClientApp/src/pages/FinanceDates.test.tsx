import { describe, it, expect, vi, afterEach } from 'vitest';
import { render, fireEvent, cleanup, waitFor } from '@testing-library/react';
import { MemoryRouter, Route, Routes } from 'react-router-dom';
import { DonationEdit } from './DonationEdit';
import { ExpenseEdit } from './ExpenseEdit';

vi.mock('../auth/AuthContext', () => ({ useAuth: () => ({ user: { role: 'Manager' } }) }));

const donation = {
  id: 5, donorName: 'Ana', amount: 10, date: '2025-04-15T00:00:00', category: 'OneTime',
  notes: null, deletedAt: null, taxId: null,
};
const expense = {
  id: 6, description: 'Vet', amount: 121, date: '2025-04-15T00:00:00', category: 'Medical',
  notes: null, deletedAt: null, photos: [], taxLines: [{ id: 1, ivaRate: 21, taxBase: 100, ivaAmount: 21 }],
};

/** Stubs the API and returns the body of the first PUT. */
function stubServer() {
  const puts: unknown[] = [];
  vi.stubGlobal('fetch', vi.fn(async (url: string, init?: RequestInit) => {
    if (url === '/api/antiforgery/token') return new Response('token');
    if (init?.method === 'PUT') { puts.push(JSON.parse(init.body as string)); return Response.json({}); }
    if (url === '/api/donations/5') return Response.json(donation);
    if (url === '/api/expenses/6') return Response.json(expense);
    if (url === '/api/expenses/6/photos') return Response.json([]);
    return new Response(null, { status: 404 });
  }));
  return puts;
}

async function changeDateAndSave(path: string, route: string, page: JSX.Element) {
  const { container, getByText } = render(
    <MemoryRouter initialEntries={[path]}><Routes><Route path={route} element={page} /><Route path="*" element={null} /></Routes></MemoryRouter>);
  await waitFor(() => expect(container.querySelector<HTMLInputElement>('input[type="date"]')?.value).toBe('2025-04-15'));
  fireEvent.change(container.querySelector('input[type="date"]')!, { target: { value: '2025-03-01' } });
  fireEvent.click(getByText('Guardar'));
}

describe('finance forms send the chosen date', () => {
  afterEach(() => { cleanup(); vi.unstubAllGlobals(); });

  it('donation edit sends the date', async () => {
    const puts = stubServer();
    await changeDateAndSave('/funds/donations/5', '/funds/donations/:id', <DonationEdit />);
    await waitFor(() => expect(puts).toHaveLength(1));
    expect(puts[0]).toMatchObject({ date: '2025-03-01' });
  });

  it('expense edit sends the date', async () => {
    const puts = stubServer();
    await changeDateAndSave('/funds/expenses/6', '/funds/expenses/:id', <ExpenseEdit />);
    await waitFor(() => expect(puts).toHaveLength(1));
    expect(puts[0]).toMatchObject({ date: '2025-03-01' });
  });
});
