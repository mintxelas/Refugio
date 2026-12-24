import { Stack } from 'expo-router';
import { colors, typography } from '@/theme';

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
      <Stack.Screen name="change-password" options={{ title: 'Cambiar contraseña' }} />
    </Stack>
  );
}
