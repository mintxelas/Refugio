import { fireEvent, render, screen } from '@testing-library/react-native';
import { useState } from 'react';
import { SelectField } from '@/components/select-field';

const options = [{ value: 1, label: 'Rex (Galgo)' }, { value: 2, label: 'Luna (Mestizo)' }];

function Harness() {
  const [value, setValue] = useState<number | null>(null);
  return <SelectField label="Seleccionar perro" placeholder="-- Seleccionar perro --" value={value} options={options} onChange={setValue} />;
}

test('the field shows the placeholder until a value is chosen', async () => {
  await render(<Harness />);

  expect(screen.getByRole('button', { name: 'Seleccionar perro' })).toHaveTextContent('-- Seleccionar perro --', { exact: false });
  expect(screen.queryByText('Rex (Galgo)')).not.toBeOnTheScreen();
});

test('choosing an option closes the list and shows the option', async () => {
  await render(<Harness />);

  await fireEvent.press(screen.getByRole('button', { name: 'Seleccionar perro' }));
  await fireEvent.press(screen.getByRole('button', { name: 'Luna (Mestizo)' }));

  expect(screen.queryByRole('button', { name: 'Rex (Galgo)' })).not.toBeOnTheScreen();
  expect(screen.getByRole('button', { name: 'Seleccionar perro' })).toHaveTextContent('Luna (Mestizo)', { exact: false });
});
