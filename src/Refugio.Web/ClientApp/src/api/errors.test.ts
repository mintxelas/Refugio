import { describe, it, expect } from 'vitest';
import { actionErrorMessage } from './errors';
import { ApiError } from './client';

describe('actionErrorMessage', () => {
  it.each([
    [401, 'Tu sesión ha caducado. Vuelve a iniciar sesión.'],
    [403, 'No tienes permiso para esta acción.'],
    [404, 'El registro ya no existe.'],
    [500, 'Error al completar la acción.'],
  ])('explains a %i', (status, message) => {
    expect(actionErrorMessage(new ApiError(status, ''))).toBe(message);
  });

  it('explains a 409 with the reason the server gave', () => {
    expect(actionErrorMessage(new ApiError(409, 'Dog 5 still has adoptions.')))
      .toBe('No se puede completar la acción: Dog 5 still has adoptions.');
  });

  it('explains a 409 without a reason', () => {
    expect(actionErrorMessage(new ApiError(409, '')))
      .toBe('No se puede completar la acción: un registro relacionado lo impide.');
  });

  it('explains an error that is not an ApiError', () => {
    expect(actionErrorMessage(new TypeError('network'))).toBe('Error al completar la acción.');
  });
});
