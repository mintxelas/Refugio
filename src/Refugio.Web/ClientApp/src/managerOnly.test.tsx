import { describe, it, expect, vi, afterEach } from 'vitest';
import { render, screen, cleanup, waitFor } from '@testing-library/react';
import App from './App';

const donation = {
  id: 4, donorName: 'Ana', amount: 10, date: '2025-04-15T00:00:00', category: 'OneTime',
  notes: null, deletedAt: null, taxId: null,
};

const adoption = {
  id: 5, dogId: 1, dog: null, applicantName: 'Ana', applicantEmail: null, applicantPhone: null,
  type: 'Adoption', status: 'Applied', notes: null, createdAt: '2025-04-15T00:00:00', updatedAt: null,
  deletedAt: null, preAdoptionDate: null, adoptionDate: null, preAdoptionFeeCharged: false,
  adoptionFeeCharged: false, preAdoptionFeePaymentMethod: null, adoptionFeePaymentMethod: null,
};

function signInAs(role: 'Manager' | 'Volunteer') {
  vi.stubGlobal('fetch', vi.fn(async (url: string) => {
    if (url === '/api/auth/me') return Response.json({ id: 2, name: 'Sam', email: 'sam@x.org', role });
    if (url === '/api/adoptions') return Response.json([adoption]);
    if (url === '/api/adoptions/5') return Response.json(adoption);
    if (url === '/api/dogs') return Response.json([]);
    if (url === '/api/donations/4') return Response.json(donation);
    return new Promise<Response>(() => {});
  }));
}

async function open(path: string, heading: string) {
  window.history.pushState({}, '', path);
  render(<App />);
  await screen.findByRole('heading', { name: heading });
}

const exportPages = [
  ['/adoptions', 'Adopciones', '/api/export/adoptions'],
  ['/funds?tab=donations', 'Fondos', '/api/export/donations'],
  ['/funds?tab=expenses', 'Fondos', '/api/export/expenses'],
] as const;

const exportLink = (href: string) => document.querySelector(`a[href="${href}"]`);

describe('volunteer contact data and CSV exports', () => {
  afterEach(() => { cleanup(); vi.unstubAllGlobals(); });

  it.each(exportPages)('hides the export on %s from a volunteer', async (path, heading, href) => {
    signInAs('Volunteer');
    await open(path, heading);

    expect(exportLink(href)).toBeNull();
    expect(screen.queryByText('Voluntarios')).toBeNull();
  });

  it.each(exportPages)('shows the export on %s to a manager', async (path, heading, href) => {
    signInAs('Manager');
    await open(path, heading);

    expect(exportLink(href)).not.toBeNull();
    expect(screen.queryByText('Voluntarios')).not.toBeNull();
  });

  it.each(['/volunteers', '/volunteers/3'])('sends a volunteer away from %s', async path => {
    signInAs('Volunteer');
    window.history.pushState({}, '', path);
    render(<App />);

    await waitFor(() => expect(window.location.pathname).toBe('/'));
  });
});

describe('donor tax ID field', () => {
  afterEach(() => { cleanup(); vi.unstubAllGlobals(); });

  it('is hidden from a volunteer editing a donation', async () => {
    signInAs('Volunteer');
    await open('/funds/donations/4', 'Editar donación');

    expect(screen.queryByText('NIF / CIF')).toBeNull();
  });

  it.each([
    ['Volunteer', '/funds/donations/new', 'Añadir donación'],
    ['Manager', '/funds/donations/4', 'Editar donación'],
  ] as const)('is shown to a %s on %s', async (role, path, heading) => {
    signInAs(role);
    await open(path, heading);

    expect(screen.queryByText('NIF / CIF')).not.toBeNull();
  });
});

const managerActions = [
  ['/adoptions', 'Adopciones', 'Avanzar'],
  ['/adoptions/5', 'Editar Adopción', 'Guardar'],
] as const;

describe('adoption actions the API reserves for managers', () => {
  afterEach(() => { cleanup(); vi.unstubAllGlobals(); });

  it.each(managerActions)('on %s (%s) hides %s from a volunteer', async (path, heading, action) => {
    signInAs('Volunteer');
    await open(path, heading);

    expect(screen.queryByRole('button', { name: action })).toBeNull();
  });

  it.each(managerActions)('on %s (%s) shows %s to a manager', async (path, heading, action) => {
    signInAs('Manager');
    await open(path, heading);

    expect(screen.queryByRole('button', { name: action })).not.toBeNull();
  });
});
