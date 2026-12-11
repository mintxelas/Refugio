import { describe, it, expect, vi, afterEach } from 'vitest';
import { render, screen, cleanup, waitFor } from '@testing-library/react';
import App from './App';

function signInAs(role: 'Manager' | 'Volunteer') {
  vi.stubGlobal('fetch', vi.fn(async (url: string) => {
    if (url === '/api/auth/me') return Response.json({ id: 2, name: 'Sam', email: 'sam@x.org', role });
    if (url === '/api/adoptions' || url === '/api/dogs') return Response.json([]);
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
