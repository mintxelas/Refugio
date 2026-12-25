import { Stack } from 'expo-router';
import { useAuth } from '@/auth/auth-context';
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

/** The web's RequireManager screens: anyone else who opens one lands on Inicio, as on the web. */
const managerTitles = [
  ['volunteers/index', 'Voluntarios'],
  ['volunteers/new', 'Añadir voluntario'],
  ['volunteers/[id]', 'Editar voluntario'],
  ['admin/deleted', 'Eliminados'],
  ['settings', 'Ajustes'],
];

/** The tabs, with every other screen pushed over them under a header with a back button. */
export default function AppLayout() {
  const isManager = useAuth().user?.role === 'Manager';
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
      <Stack.Protected guard={isManager} redirectTo="(tabs)">
        {managerTitles.map(([name, title]) => <Stack.Screen key={name} name={name} options={{ title }} />)}
      </Stack.Protected>
    </Stack>
  );
}
