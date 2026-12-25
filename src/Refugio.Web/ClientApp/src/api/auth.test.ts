import { describe, it, expect, vi, afterEach } from 'vitest';
import { authApi } from './auth';

describe('logging out and in again', () => {
  afterEach(() => vi.unstubAllGlobals());

  it('asks for a new antiforgery token after a logout the server answers with an empty 200', async () => {
    let tokens = 0;
    const sent: (string | undefined)[] = [];
    vi.stubGlobal('fetch', vi.fn(async (url: string, init?: RequestInit) => {
      if (url === '/api/antiforgery/token') return new Response(`token-${++tokens}`);
      sent.push((init?.headers as Record<string, string>)['X-XSRF-TOKEN']);
      if (url === '/api/auth/logout') return new Response(null, { status: 200 });
      return Response.json({ id: 1, name: 'Elena', email: 'e@x.org', role: 'Manager' });
    }));

    await authApi.login('e@x.org', 'pw');
    await authApi.logout();
    await authApi.login('e@x.org', 'pw');

    expect(sent).toEqual(['token-1', 'token-2', 'token-3']);
  });
});
