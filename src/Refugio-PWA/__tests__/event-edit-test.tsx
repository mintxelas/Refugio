import { fireEvent, renderRouter, screen, waitFor } from 'expo-router/testing-library';
import { Alert } from 'react-native';
import { authApi } from '@shared/api/auth';
import { eventsApi } from '@shared/api/events';
import { shelterEvent } from '@/test-utils/events';
import { manager, volunteer } from '@/test-utils/users';

jest.mock('@shared/api/auth', () => ({ authApi: { me: jest.fn() } }));
jest.mock('@shared/api/events', () => ({
  eventsApi: { list: jest.fn(), get: jest.fn(), create: jest.fn(), update: jest.fn(), delete: jest.fn() },
}));

const api = eventsApi as unknown as Record<keyof typeof eventsApi, jest.Mock>;
const alert = jest.spyOn(Alert, 'alert');
const fair = shelterEvent(3, {
  title: 'Feria de adopción', startDateTime: '2026-12-16T17:00:00', endDateTime: '2026-12-16T20:00:00',
  location: 'Plaza Mayor', description: 'Llevar casetas', eventType: 'Adopción', assignedVolunteers: 6,
});

beforeEach(() => {
  Object.values(api).forEach(mock => mock.mockReset());
  alert.mockReset();
  (authApi.me as jest.Mock).mockResolvedValue(manager);
  api.list.mockResolvedValue([fair]);
  api.get.mockResolvedValue(fair);
});

test('a new event on a chosen day starts at 9 for an hour and saves back to its week', async () => {
  api.create.mockResolvedValue(shelterEvent(9));
  await renderRouter('./src/app', { initialUrl: '/calendar?week=2026-12-07' });
  await fireEvent.press(await screen.findByRole('tab', { name: 'martes, 8 de diciembre' }));
  await fireEvent.press(screen.getByRole('button', { name: 'Nuevo evento' }));

  expect(await screen.findByLabelText('Inicio')).toHaveDisplayValue('2026-12-08T09:00');
  expect(screen.getByLabelText('Fin')).toHaveDisplayValue('2026-12-08T10:00');
  expect(screen.getByLabelText('Tipo')).toHaveDisplayValue('General');
  await fireEvent.changeText(screen.getByLabelText('Título'), ' Paseo ');
  await fireEvent.changeText(screen.getByLabelText('Voluntarios necesarios'), '4');
  await fireEvent.changeText(screen.getByLabelText('Lugar'), ' Parque ');
  await fireEvent.press(screen.getByRole('button', { name: 'Guardar' }));

  expect(api.create).toHaveBeenCalledWith({
    title: 'Paseo', startDateTime: '2026-12-08T09:00', endDateTime: '2026-12-08T10:00', location: 'Parque',
    description: null, eventType: 'General', assignedVolunteers: 4,
  });
  await waitFor(() => expect(screen).toHavePathname('/calendar'));
  expect(screen).toHaveSearchParams({ week: '2026-12-07' });
});

test('a new event with no day starts now and lasts an hour', async () => {
  await renderRouter('./src/app', { initialUrl: '/calendar/events/new' });

  const start = (await screen.findByLabelText('Inicio')).props.value as string;
  const end = screen.getByLabelText('Fin').props.value as string;
  expect(start).toMatch(/^\d{4}-\d\d-\d\dT\d\d:\d\d$/);
  expect(new Date(end).getTime() - new Date(start).getTime()).toBe(3600000);
});

test('an event needs a title', async () => {
  await renderRouter('./src/app', { initialUrl: '/calendar/events/new' });

  await fireEvent.press(await screen.findByRole('button', { name: 'Guardar' }));

  expect(screen.getByText('El título es obligatorio.')).toBeOnTheScreen();
  expect(api.create).not.toHaveBeenCalled();
});

test('editing an event shows and sends every field, then shows its week', async () => {
  api.update.mockResolvedValue(fair);
  await renderRouter('./src/app', { initialUrl: '/calendar/events/3' });

  expect(await screen.findByLabelText('Título')).toHaveDisplayValue('Feria de adopción');
  expect(screen.getByLabelText('Inicio')).toHaveDisplayValue('2026-12-16T17:00');
  expect(screen.getByLabelText('Fin')).toHaveDisplayValue('2026-12-16T20:00');
  expect(screen.getByLabelText('Tipo')).toHaveDisplayValue('Adopción');
  expect(screen.getByLabelText('Voluntarios necesarios')).toHaveDisplayValue('6');
  expect(screen.getByLabelText('Lugar')).toHaveDisplayValue('Plaza Mayor');
  await fireEvent.changeText(screen.getByLabelText('Descripción'), '');
  await fireEvent.changeText(screen.getByLabelText('Voluntarios necesarios'), '');
  await fireEvent.press(screen.getByRole('button', { name: 'Guardar' }));

  expect(api.update).toHaveBeenCalledWith(3, {
    title: 'Feria de adopción', startDateTime: '2026-12-16T17:00', endDateTime: '2026-12-16T20:00',
    location: 'Plaza Mayor', description: null, eventType: 'Adopción', assignedVolunteers: null,
  });
  await waitFor(() => expect(screen).toHavePathname('/calendar'));
  await fireEvent.press(await screen.findByRole('tab', { name: 'miércoles, 16 de diciembre' }));
  expect(screen.getByText('Feria de adopción')).toBeOnTheScreen();
});

test('a missing event shows the web message', async () => {
  api.get.mockRejectedValue(new Error('404'));

  await renderRouter('./src/app', { initialUrl: '/calendar/events/3' });

  expect(await screen.findByText('Evento no encontrado.')).toBeOnTheScreen();
});

test('a failed save shows the error', async () => {
  api.update.mockRejectedValue(new Error('down'));
  await renderRouter('./src/app', { initialUrl: '/calendar/events/3' });

  await fireEvent.press(await screen.findByRole('button', { name: 'Guardar' }));

  expect(await screen.findByText('Error al guardar.')).toBeOnTheScreen();
});

test('a Manager deletes the event after confirming', async () => {
  alert.mockImplementation((_title, _message, buttons) => buttons![1].onPress!());
  api.delete.mockResolvedValue(undefined);
  await renderRouter('./src/app', { initialUrl: '/calendar/events/3' });

  await fireEvent.press(await screen.findByRole('button', { name: 'Eliminar' }));

  expect(alert.mock.calls[0][0]).toBe('¿Eliminar este evento?');
  expect(api.delete).toHaveBeenCalledWith(3);
  await waitFor(() => expect(screen).toHavePathname('/calendar'));
  expect(await screen.findByRole('tab', { name: 'lunes, 14 de diciembre' })).toBeSelected();
});

test('a volunteer edits but does not delete', async () => {
  (authApi.me as jest.Mock).mockResolvedValue(volunteer);

  await renderRouter('./src/app', { initialUrl: '/calendar/events/3' });

  expect(await screen.findByRole('button', { name: 'Guardar' })).toBeOnTheScreen();
  expect(screen.queryByRole('button', { name: 'Eliminar' })).not.toBeOnTheScreen();
});

test('a new event has no Eliminar', async () => {
  await renderRouter('./src/app', { initialUrl: '/calendar/events/new' });

  await screen.findByRole('button', { name: 'Guardar' });
  expect(screen.queryByRole('button', { name: 'Eliminar' })).not.toBeOnTheScreen();
});
