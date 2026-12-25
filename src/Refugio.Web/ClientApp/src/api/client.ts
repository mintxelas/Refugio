export class ApiError extends Error {
  constructor(public status: number, message: string) {
    super(message);
    this.name = 'ApiError';
  }
}

const JSON_HEADERS = { 'Content-Type': 'application/json' };
const CSRF_HEADER = 'X-XSRF-TOKEN';

// CSRF (double-submit header): the antiforgery cookie stays HttpOnly, so the SPA fetches the
// matching request token once and echoes it back on every mutating call. Cached in memory —
// the token endpoint reuses the same cookie-bound token for the life of the session.
let csrfTokenPromise: Promise<string> | null = null;

function getCsrfToken(): Promise<string> {
  csrfTokenPromise ??= fetch('/api/antiforgery/token', { credentials: 'include' })
    .then(res => res.text());
  return csrfTokenPromise;
}

/**
 * The antiforgery token embeds the caller's identity at issue time, so a token fetched while
 * anonymous stops validating once the user logs in (and vice versa on logout). Call this right
 * after a successful login/logout so the next mutating call fetches a token matching the new
 * identity, instead of failing with a stale-token 400.
 */
export function resetCsrfToken(): void {
  csrfTokenPromise = null;
}

/** The reason in a problem-details answer, or the body text when it is not one. */
function messageOf(body: string): string {
  try {
    const detail = (JSON.parse(body) as { detail?: unknown }).detail;
    return typeof detail === 'string' ? detail : body;
  } catch {
    return body;
  }
}

/** 401 and 403 carry no useful body; other errors carry the server's message. */
async function toApiError(res: Response): Promise<ApiError> {
  if (res.status === 401) return new ApiError(401, 'unauthorized');
  if (res.status === 403) return new ApiError(403, 'forbidden');
  let msg = res.statusText;
  try { msg = messageOf(await res.text()); } catch { /* ignore */ }
  return new ApiError(res.status, msg);
}

async function request<T>(method: string, url: string, body?: unknown): Promise<T> {
  const headers: Record<string, string> = body !== undefined ? { ...JSON_HEADERS } : {};
  if (method !== 'GET') headers[CSRF_HEADER] = await getCsrfToken();
  const res = await fetch(url, {
    method,
    credentials: 'include',
    headers,
    body: body !== undefined ? JSON.stringify(body) : undefined,
  });
  if (!res.ok) throw await toApiError(res);
  // An empty answer (204, or a 200 such as logout's) has no JSON to parse.
  const text = await res.text();
  return (text ? JSON.parse(text) : undefined) as T;
}

/** Builds a query string, skipping undefined/null/empty values. */
export const qs = (params: Record<string, string | number | undefined | null>) => {
  const parts = Object.entries(params)
    .filter(([, v]) => v !== undefined && v !== null && v !== '')
    .map(([k, v]) => `${k}=${encodeURIComponent(String(v))}`);
  return parts.length ? '?' + parts.join('&') : '';
};

export const api = {
  get:    <T>(url: string) => request<T>('GET', url),
  post:   <T>(url: string, body?: unknown) => request<T>('POST', url, body),
  put:    <T>(url: string, body?: unknown) => request<T>('PUT', url, body),
  del:    (url: string) => request<void>('DELETE', url),
};

/** Multipart upload — no JSON headers; returns parsed JSON response. */
export async function upload<T>(url: string, form: FormData): Promise<T> {
  const res = await fetch(url, {
    method: 'POST',
    credentials: 'include',
    headers: { [CSRF_HEADER]: await getCsrfToken() },
    body: form,
  });
  if (!res.ok) throw await toApiError(res);
  return res.json() as Promise<T>;
}
