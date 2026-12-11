import { describe, it, expect, vi, afterEach } from 'vitest';
import { render, screen, cleanup } from '@testing-library/react';
import { MemoryRouter, Route, Routes } from 'react-router-dom';
import { MedicalRecordEdit } from './MedicalRecordEdit';
import { MedicationEdit } from './MedicationEdit';

vi.mock('../auth/AuthContext', () => ({
  useAuth: () => ({ user: { id: 1, name: 'Elena', email: 'e@x.org', role: 'Manager' } }),
}));

function renderAt(path: string, route: string, element: React.ReactNode) {
  render(<MemoryRouter initialEntries={[path]}><Routes><Route path={route} element={element} /></Routes></MemoryRouter>);
}

describe('edit pages are for existing records only', () => {
  afterEach(() => { cleanup(); vi.unstubAllGlobals(); });

  it('/medical/new is not a create form', async () => {
    vi.stubGlobal('fetch', vi.fn(async () => new Response(null, { status: 404 })));

    renderAt('/dogs/5/medical/new', '/dogs/:dogId/medical/:id', <MedicalRecordEdit />);

    expect(await screen.findByText('Registro no encontrado.')).toBeTruthy();
    expect(screen.queryByText('Añadir registro médico')).toBeNull();
  });

  it('/medications/new is not a create form', async () => {
    vi.stubGlobal('fetch', vi.fn(async () => new Response(null, { status: 404 })));

    renderAt('/dogs/5/medications/new', '/dogs/:dogId/medications/:id', <MedicationEdit />);

    expect(await screen.findByText('Medicamento no encontrado.')).toBeTruthy();
    expect(screen.queryByText('Añadir medicamento')).toBeNull();
  });
});
