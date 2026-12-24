import { formatEuro } from '@shared/format';
import { DOG_STATUS_LABELS } from '@shared/labels';
import type { DogStatus } from '@shared/types';

test('the PWA uses the web SPA modules, not copies', () => {
  const status: DogStatus = 'Available';

  expect(DOG_STATUS_LABELS[status]).toBe('Disponible');
  expect(formatEuro(12.5)).toBe(new Intl.NumberFormat('es-ES', { style: 'currency', currency: 'EUR' }).format(12.5));
});
