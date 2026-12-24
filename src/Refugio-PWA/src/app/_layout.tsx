import { Stack } from 'expo-router';
import { ActivityIndicator, View } from 'react-native';
import { AuthProvider, useAuth } from '@/auth/auth-context';
import { colors } from '@/theme';

export default function RootLayout() {
  return (
    <AuthProvider>
      <SessionStack />
    </AuthProvider>
  );
}

function SessionStack() {
  const { user, loading } = useAuth();
  if (loading) {
    return (
      <View style={{ flex: 1, justifyContent: 'center' }}>
        <ActivityIndicator size="large" color={colors.primary} />
      </View>
    );
  }
  return (
    <Stack screenOptions={{ headerShown: false }}>
      <Stack.Protected guard={!!user} redirectTo="login">
        <Stack.Screen name="(app)" />
      </Stack.Protected>
      <Stack.Protected guard={!user} redirectTo="(app)">
        <Stack.Screen name="login" />
      </Stack.Protected>
    </Stack>
  );
}
