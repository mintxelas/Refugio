import { fireEvent, render, screen } from '@testing-library/react-native';
import { authApi } from '@shared/api/auth';
import { ApiError } from '@shared/api/client';
import { ChangePassword } from '@/screens/change-password';

jest.mock('@shared/api/auth', () => ({ authApi: { changePassword: jest.fn() } }));

const changePassword = authApi.changePassword as jest.Mock;

beforeEach(() => changePassword.mockReset());

async function submit(current: string, newPw: string, confirm: string) {
  await render(<ChangePassword />);
  await fireEvent.changeText(screen.getByLabelText('Contraseña actual'), current);
  await fireEvent.changeText(screen.getByLabelText('Nueva contraseña'), newPw);
  await fireEvent.changeText(screen.getByLabelText('Confirmar nueva contraseña'), confirm);
  await fireEvent.press(screen.getByText('Actualizar contraseña'));
}

test('the web validation rules apply before calling the server', async () => {
  await submit('', '123', '456');

  expect(screen.getByText('La contraseña actual es obligatoria.')).toBeOnTheScreen();
  expect(screen.getByText('La nueva contraseña debe tener al menos 6 caracteres.')).toBeOnTheScreen();
  expect(screen.getByText('Las contraseñas no coinciden.')).toBeOnTheScreen();
  expect(changePassword).not.toHaveBeenCalled();
});

test('a valid change calls the server and confirms', async () => {
  changePassword.mockResolvedValue({ success: true });

  await submit('shelter123', 'nueva123', 'nueva123');

  await screen.findByText('Contraseña cambiada correctamente.');
  expect(changePassword).toHaveBeenCalledWith('shelter123', 'nueva123', 'nueva123');
  expect(screen.getByLabelText('Contraseña actual').props.value).toBe('');
});

test('a 400 says the current password is wrong', async () => {
  changePassword.mockRejectedValue(new ApiError(400, 'bad'));

  await submit('wrong', 'nueva123', 'nueva123');

  await screen.findByText('La contraseña actual es incorrecta.');
});

test('any other failure shows the generic error', async () => {
  changePassword.mockRejectedValue(new ApiError(500, 'boom'));

  await submit('shelter123', 'nueva123', 'nueva123');

  await screen.findByText('Error al cambiar la contraseña.');
});
