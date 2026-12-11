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

const dog = {
  id: 1, name: 'Rex', breed: 'Mix', ageMonths: 12, gender: 'Male', status: 'Available', photoUrl: null,
  traits: null, notes: null, arrivalDate: '2025-04-15T00:00:00', weightKg: 10, deletedAt: null,
};

const expense = {
  id: 3, description: 'Pienso', amount: 10, date: '2025-04-15T00:00:00', category: 'Other',
  notes: null, deletedAt: null, taxLines: [],
};

function signInAs(role: 'Manager' | 'Volunteer', refuseStatusChanges = false) {
  vi.stubGlobal('fetch', vi.fn(async (url: string) => {
    if (url === '/api/antiforgery/token') return new Response('token');
    if (refuseStatusChanges && (url.endsWith('/status') || url.endsWith('/advance'))) return new Response(null, { status: 403 });
    if (url === '/api/dogs/1') return Response.json(dog);
    if (url === '/api/dogs/1/photos') return Response.json([{ id: 9, dogId: 1, url: '/photos/a.jpg', isDefault: false, uploadedAt: '2025-04-15T00:00:00' }]);
    if (url === '/api/expenses/3') return Response.json(expense);
    if (url === '/api/expenses/3/photos') return Response.json([{ id: 8, expenseId: 3, url: '/photos/b.jpg', uploadedAt: '2025-04-15T00:00:00' }]);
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

const photoPages = [
  ['/dogs/1/edit', 'Editar Rex'],
  ['/funds/expenses/3', 'Editar gasto'],
] as const;

describe('photo deletion the API reserves for managers', () => {
  afterEach(() => { cleanup(); vi.unstubAllGlobals(); });

  it.each(photoPages)('on %s hides the delete button from a volunteer', async (path, heading) => {
    signInAs('Volunteer');
    await open(path, heading);
    await waitFor(() => expect(document.querySelector('img[src^="/photos/"]')).not.toBeNull());

    expect(screen.queryByTitle('Eliminar foto')).toBeNull();
  });

  it.each(photoPages)('on %s shows the delete button to a manager', async (path, heading) => {
    signInAs('Manager');
    await open(path, heading);

    expect(await screen.findByTitle('Eliminar foto')).not.toBeNull();
  });
});

describe('refused adoption status changes', () => {
  afterEach(() => { cleanup(); vi.unstubAllGlobals(); });

  it.each(['Avanzar', 'Rechazar'])('tell the manager when %s fails', async action => {
    signInAs('Manager', true);
    vi.stubGlobal('confirm', () => true);
    await open('/adoptions', 'Adopciones');

    screen.getAllByRole('button', { name: action })[0].click();

    expect(await screen.findByText('No tienes permiso para esta acción.')).not.toBeNull();
  });
});
