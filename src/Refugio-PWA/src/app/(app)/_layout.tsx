import { Stack } from 'expo-router';
import { colors, typography } from '@/theme';

/** Header titles; a screen that loads a record replaces its own with the record's name. */
const titles = [
  ['change-password', 'Cambiar contraseña'],
  ['health/index', 'Salud'],
  ['health/urgent-medications', 'Medicamentos urgentes'],
  ['calendar/index', 'Calendario'],
  ['calendar/events/new', 'Nuevo evento'],
  ['calendar/events/[id]', 'Editar evento'],
  ['reports', 'Informes'],
  ['volunteers', 'Voluntarios'],
  ['admin/deleted', 'Eliminados'],
  ['settings', 'Ajustes'],
  ['dogs/new', 'Registrar Perro'],
  ['dogs/[id]/index', 'Perro'],
  ['dogs/[id]/edit', 'Editar perro'],
  ['dogs/[id]/medical/[recordId]', 'Editar registro médico'],
  ['dogs/[id]/medications/[medicationId]', 'Editar medicamento'],
  ['adoptions/new', 'Nueva solicitud'],
  ['adoptions/[id]', 'Editar Adopción'],
  ['funds/donations/new', 'Añadir donación'],
  ['funds/donations/[id]', 'Editar donación'],
  ['funds/expenses/new', 'Añadir gasto'],
  ['funds/expenses/[id]', 'Editar gasto'],
  ['funds/goals/new', 'Añadir objetivo'],
  ['funds/goals/[id]', 'Editar objetivo'],
];

/** The tabs, with every other screen pushed over them under a header with a back button. */
export default function AppLayout() {
  return (
    <Stack
      screenOptions={{
        headerStyle: { backgroundColor: colors.surfaceContainer },
        headerTintColor: colors.primary,
        headerTitleStyle: typography.labelMd,
        headerBackTitle: 'Atrás',
      }}
    >
      <Stack.Screen name="(tabs)" options={{ headerShown: false }} />
      {titles.map(([name, title]) => <Stack.Screen key={name} name={name} options={{ title }} />)}
    </Stack>
  );
}
