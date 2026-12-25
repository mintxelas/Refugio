import { fireEvent, renderRouter, screen, waitFor } from 'expo-router/testing-library';
import { authApi } from '@shared/api/auth';
import { financeApi } from '@shared/api/finance';
import { goal } from '@/test-utils/funds';
import { manager } from '@/test-utils/users';

jest.mock('@shared/api/auth', () => ({ authApi: { me: jest.fn() } }));
jest.mock('@shared/api/finance', () => ({
  financeApi: { getDonationsPaged: jest.fn(), getGoals: jest.fn(), getGoal: jest.fn(), createGoal: jest.fn(), updateGoal: jest.fn() },
}));

const api = financeApi as unknown as Record<keyof typeof financeApi, jest.Mock>;
const van = goal(5, { title: 'Furgoneta', description: 'Para traslados', targetAmount: 1000, currentAmount: 250, deadline: '2027-03-01T00:00:00' });

beforeEach(() => {
  Object.values(api).forEach(mock => mock.mockReset());
  (authApi.me as jest.Mock).mockResolvedValue(manager);
  api.getGoals.mockResolvedValue([van]);
  api.getGoal.mockResolvedValue(van);
});

async function openGoals() {
  await renderRouter('./src/app', { initialUrl: '/funds?tab=goals' });
  await screen.findByText('Furgoneta');
}

test('a new goal starts at 0 raised and saves back to Objetivos', async () => {
  api.createGoal.mockResolvedValue(goal(9));
  await openGoals();

  await fireEvent.press(screen.getByRole('button', { name: 'Añadir objetivo' }));
  expect(await screen.findByLabelText('Importe actual')).toHaveDisplayValue('0');
  await fireEvent.changeText(screen.getByLabelText('Título'), ' Vacunas ');
  await fireEvent.changeText(screen.getByLabelText('Importe objetivo'), '500,50');
  await fireEvent.changeText(screen.getByLabelText('Importe actual'), '');
  await fireEvent.press(screen.getByRole('button', { name: 'Guardar' }));

  expect(api.createGoal).toHaveBeenCalledWith({
    title: 'Vacunas', description: null, targetAmount: 500.5, currentAmount: 0, deadline: null,
  });
  await waitFor(() => expect(screen).toHavePathname('/funds'));
  expect(screen.getByRole('tab', { name: 'Objetivos' })).toBeSelected();
});

test('a goal needs a title and a target over 0', async () => {
  await openGoals();
  await fireEvent.press(screen.getByRole('button', { name: 'Añadir objetivo' }));

  await fireEvent.press(await screen.findByRole('button', { name: 'Guardar' }));

  expect(screen.getByText('El título es obligatorio.')).toBeOnTheScreen();
  expect(screen.getByText('El importe objetivo debe ser mayor que 0.')).toBeOnTheScreen();
  expect(api.createGoal).not.toHaveBeenCalled();
});

test('editing a goal shows and sends every field', async () => {
  api.updateGoal.mockResolvedValue(van);
  await openGoals();

  await fireEvent.press(screen.getByRole('link', { name: 'Furgoneta' }));
  expect(await screen.findByLabelText('Título')).toHaveDisplayValue('Furgoneta');
  expect(screen.getByLabelText('Descripción')).toHaveDisplayValue('Para traslados');
  expect(screen.getByLabelText('Importe objetivo')).toHaveDisplayValue('1000');
  expect(screen.getByLabelText('Fecha límite')).toHaveDisplayValue('2027-03-01');
  await fireEvent.changeText(screen.getByLabelText('Importe actual'), '300');
  await fireEvent.press(screen.getByRole('button', { name: 'Guardar' }));

  expect(api.updateGoal).toHaveBeenCalledWith(5, {
    title: 'Furgoneta', description: 'Para traslados', targetAmount: 1000, currentAmount: 300, deadline: '2027-03-01',
  });
  await waitFor(() => expect(screen).toHavePathname('/funds'));
});

test('a missing goal shows the web message', async () => {
  api.getGoal.mockRejectedValue(new Error('404'));

  await renderRouter('./src/app', { initialUrl: '/funds/goals/5' });

  expect(await screen.findByText('Objetivo no encontrado.')).toBeOnTheScreen();
});

test('a failed save shows the error', async () => {
  api.updateGoal.mockRejectedValue(new Error('down'));
  await renderRouter('./src/app', { initialUrl: '/funds/goals/5' });

  await fireEvent.press(await screen.findByRole('button', { name: 'Guardar' }));

  expect(await screen.findByText('Error al guardar.')).toBeOnTheScreen();
});
