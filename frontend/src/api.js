export class ApiError extends Error {
  constructor(message, status, fieldErrors = {}) { super(message); this.name = 'ApiError'; this.status = status; this.fieldErrors = fieldErrors; }
}

let csrfToken;
export function resetCsrf() { csrfToken = undefined; }

export async function api(path, { method = 'GET', body, signal, responseType } = {}) {
  if (method !== 'GET' && !csrfToken) {
    const response = await fetch('/api/auth/csrf', { credentials: 'same-origin', signal });
    if (!response.ok) throw new ApiError('Unable to prepare this request. Please try again.', response.status);
    csrfToken = (await response.json()).token;
  }
  let response;
  try {
    response = await fetch(`/api${path}`, {
      method, signal, credentials: 'same-origin',
      headers: { ...(body !== undefined ? { 'Content-Type': 'application/json' } : {}), ...(method !== 'GET' ? { 'X-CSRF-TOKEN': csrfToken } : {}) },
      ...(body !== undefined ? { body: JSON.stringify(body) } : {}),
    });
  } catch (error) {
    if (error.name === 'AbortError') throw error;
    throw new ApiError('We could not connect to the server. Check your connection and try again.', 0);
  }
  if (!response.ok) {
    const problem = await response.json().catch(() => ({}));
    if (response.status === 400) resetCsrf();
    if (response.status === 401 && path !== '/auth/login') window.dispatchEvent(new Event('salon:session-expired'));
    throw new ApiError(response.status === 429 ? 'Too many sign-in attempts. Please wait a minute and try again.' :
      problem.title || (response.status === 401 ? 'Please sign in to continue.' : 'Something went wrong. Please try again.'), response.status, problem.errors || {});
  }
  if (responseType === 'download') {
    const disposition = response.headers.get('Content-Disposition') || '';
    const fileName = /filename\*=UTF-8''([^;]+)/i.exec(disposition)?.[1] || /filename="?([^";]+)"?/i.exec(disposition)?.[1] || 'export.csv';
    return { blob: await response.blob(), fileName: decodeURIComponent(fileName) };
  }
  return response.status === 204 ? null : response.json();
}
