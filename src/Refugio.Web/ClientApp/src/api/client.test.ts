import { describe, it, expect, vi, afterEach } from 'vitest';
import { qs, api, ApiError } from './client';

function stubFetch(status: number, body = '') {
  vi.stubGlobal('fetch', vi.fn(async (url: string) =>
    url === '/api/antiforgery/token' ? new Response('token') : new Response(body || null, { status })));
}

describe('api errors', () => {
  afterEach(() => vi.unstubAllGlobals());

  it('rejects a 403 with a forbidden ApiError', async () => {
    stubFetch(403);
    await expect(api.post('/api/dogs/1/restore')).rejects.toEqual(new ApiError(403, 'forbidden'));
  });

  it('rejects a 409 with the detail of the problem answer', async () => {
    stubFetch(409, JSON.stringify({ title: 'Conflict', status: 409, detail: 'Dog 5 still has adoptions.' }));
    await expect(api.del('/api/dogs/5')).rejects.toEqual(new ApiError(409, 'Dog 5 still has adoptions.'));
  });

  it('rejects another error with the body text', async () => {
    stubFetch(500, 'boom');
    await expect(api.get('/api/dogs')).rejects.toEqual(new ApiError(500, 'boom'));
  });

  it('rejects a 401 with an unauthorized ApiError', async () => {
    stubFetch(401);
    await expect(api.get('/api/volunteers')).rejects.toEqual(new ApiError(401, 'unauthorized'));
  });
});

describe('qs', () => {
  it('builds a query string from defined values', () => {
    expect(qs({ search: 'fido', page: 2 })).toBe('?search=fido&page=2');
  });

  it('skips undefined, null and empty-string values', () => {
    expect(qs({ search: undefined, status: null, empty: '', page: 1 })).toBe('?page=1');
  });

  it('returns empty string when nothing to encode', () => {
    expect(qs({ search: undefined })).toBe('');
  });

  it('url-encodes values', () => {
    expect(qs({ search: 'a b&c' })).toBe('?search=a%20b%26c');
  });
});
