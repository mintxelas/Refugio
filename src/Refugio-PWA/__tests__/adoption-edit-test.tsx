import { fireEvent, renderRouter, screen } from 'expo-router/testing-library';
import { Alert } from 'react-native';
import { adoptionsApi } from '@shared/api/adoptions';
import { authApi } from '@shared/api/auth';
import { adoption } from '@/test-utils/adoptions';
import { dog } from '@/test-utils/dogs';
import { manager, volunteer } from '@/test-utils/users';

jest.mock('@shared/api/auth', () => ({ authApi: { me: jest.fn() } }));
jest.mock('@shared/api/adoptions', () => ({
  adoptionsApi: { list: jest.fn(), get: jest.fn(), update: jest.fn(), delete: jest.fn() },
}));

const api = adoptionsApi as unknown as Record<keyof typeof adoptionsApi, jest.Mock>;
const alert = jest.spyOn(Alert, 'alert');
const ana = adoption(4, {
  applicantName: 'Ana', applicantEmail: 'ana@example.org', applicantPhone: '600111222', type: 'Foster',
  status: 'Interview', notes: 'Tiene jardín', preAdoptionDate: '2026-11-10T00:00:00', preAdoptionFeeCharged: true,
  preAdoptionFeePaymentMethod: 'Bizum', dog: dog(7, { name: 'Rex', breed: 'Galgo' }),
});

beforeEach(() => {
  Object.values(api).forEach(mock => mock.mockReset());
  alert.mockReset();
  (authApi.me as jest.Mock).mockResolvedValue(manager);
  api.list.mockResolvedValue([ana]);
  api.get.mockResolvedValue(ana);
});

async function openAna() {
  await renderRouter('./src/app', { initialUrl: '/adoptions' });
  await fireEvent.press(await screen.findByRole('radio', { name: /^Entrevista/ }));
  await fireEvent.press(screen.getByRole('link', { name: 'Ana' }));
  await screen.findByDisplayValue('Ana');
}

test('the edit shows the dog and every field of the adoption', async () => {
  await openAna();

  expect(api.get).toHaveBeenCalledWith(4);
  expect(screen.getByText('Rex')).toBeOnTheScreen();
  expect(screen.getByText('Galgo')).toBeOnTheScreen();
  expect(screen.getByLabelText('Email')).toHaveDisplayValue('ana@example.org');
  expect(screen.getByLabelText('Teléfono')).toHaveDisplayValue('600111222');
  expect(screen.getByRole('radio', { name: 'Acogida' })).toBeChecked();
  expect(screen.getByRole('radio', { name: 'Entrevista' })).toBeChecked();
  expect(screen.getByLabelText('Notas')).toHaveDisplayValue('Tiene jardín');
  expect(screen.getByLabelText('Fecha de pre-adopción')).toHaveDisplayValue('2026-11-10');
  expect(screen.getByLabelText('Fecha de adopción')).toHaveDisplayValue('');
  expect(screen.getByRole('switch', { name: 'Cuota pre-adopción cobrada' })).toBeChecked();
  expect(screen.getByRole('button', { name: 'Forma de pago pre-adopción' })).toHaveTextContent('Bizum', { exact: false });
  expect(screen.getByRole('switch', { name: 'Cuota de adopción cobrada' })).not.toBeChecked();
});

test('a missing adoption shows the web message', async () => {
  api.get.mockRejectedValue(new Error('404'));

  await renderRouter('./src/app', { initialUrl: '/adoptions/4' });

  expect(await screen.findByText('Adopción no encontrada.')).toBeOnTheScreen();
});

test('a Manager saves every field and returns to the list', async () => {
  api.update.mockResolvedValue(ana);
  await openAna();

  await fireEvent.changeText(screen.getByLabelText('Teléfono'), ' ');
  await fireEvent.press(screen.getByRole('radio', { name: 'Aprobada' }));
  await fireEvent.changeText(screen.getByLabelText('Fecha de adopción'), '2026-12-01');
  await fireEvent(screen.getByRole('switch', { name: 'Cuota de adopción cobrada' }), 'valueChange', true);
  await fireEvent.press(screen.getByRole('button', { name: 'Forma de pago de adopción' }));
  await fireEvent.press(screen.getByRole('button', { name: 'Transferencia' }));
  await fireEvent.press(screen.getByRole('button', { name: 'Forma de pago pre-adopción' }));
  await fireEvent.press(screen.getAllByRole('button', { name: '— Forma de pago —' }).at(-1)!);
  await fireEvent.press(screen.getByRole('button', { name: 'Guardar' }));

  expect(api.update).toHaveBeenCalledWith(4, {
    applicantName: 'Ana', applicantEmail: 'ana@example.org', applicantPhone: null, type: 'Foster', status: 'Approved',
    notes: 'Tiene jardín', preAdoptionDate: '2026-11-10', adoptionDate: '2026-12-01',
    preAdoptionFeeCharged: true, adoptionFeeCharged: true,
    preAdoptionFeePaymentMethod: null, adoptionFeePaymentMethod: 'Transfer',
  });
  expect(screen).toHavePathname('/adoptions');
});

test('saving needs the applicant name', async () => {
  await openAna();

  await fireEvent.changeText(screen.getByLabelText('Nombre del solicitante'), ' ');
  await fireEvent.press(screen.getByRole('button', { name: 'Guardar' }));

  expect(screen.getByText('El nombre del solicitante es obligatorio.')).toBeOnTheScreen();
  expect(api.update).not.toHaveBeenCalled();
});

test('a failed save shows the error', async () => {
  api.update.mockRejectedValue(new Error('down'));
  await openAna();

  await fireEvent.press(screen.getByRole('button', { name: 'Guardar' }));

  expect(await screen.findByText('Error al guardar.')).toBeOnTheScreen();
});

test('a Manager deletes the adoption after confirming', async () => {
  alert.mockImplementation((_title, _message, buttons) => buttons![1].onPress!());
  api.delete.mockResolvedValue(undefined);
  await openAna();

  await fireEvent.press(screen.getByRole('button', { name: 'Eliminar' }));

  expect(alert.mock.calls[0][0]).toBe('¿Eliminar esta adopción?');
  expect(api.delete).toHaveBeenCalledWith(4);
  expect(screen).toHavePathname('/adoptions');
});

test('a volunteer can read but neither save nor delete', async () => {
  (authApi.me as jest.Mock).mockResolvedValue(volunteer);

  await openAna();

  expect(screen.queryByRole('button', { name: 'Guardar' })).not.toBeOnTheScreen();
  expect(screen.queryByRole('button', { name: 'Eliminar' })).not.toBeOnTheScreen();
});
