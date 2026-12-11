import { ApiError } from './client';

/** A user-facing message for a refused action (restore, purge, photo actions). */
export function actionErrorMessage(e: unknown): string {
  if (!(e instanceof ApiError)) return 'Error al completar la acción.';
  switch (e.status) {
    case 401: return 'Tu sesión ha caducado. Vuelve a iniciar sesión.';
    case 403: return 'No tienes permiso para esta acción.';
    case 404: return 'El registro ya no existe.';
    case 409: return `No se puede completar la acción: ${e.message || 'un registro relacionado lo impide.'}`;
    default: return 'Error al completar la acción.';
  }
}
