import { Tabs } from 'expo-router/js-tabs';
import { useSafeAreaInsets } from 'react-native-safe-area-context';
import { Icon } from '@/components/icon';
import { colors, typography } from '@/theme';

const tabs = [
  { name: 'index', title: 'Inicio', icon: 'dashboard' },
  { name: 'dogs', title: 'Perros', icon: 'pets' },
  { name: 'adoptions', title: 'Adopciones', icon: 'favorite' },
  { name: 'funds', title: 'Fondos', icon: 'payments' },
  { name: 'more', title: 'Más', icon: 'menu' },
];

/** Room for the 28 px icon box, a 16 px labelSm line and the bar's 5 px paddings; the default 49 clips Inter. */
const barHeight = 56;

export default function TabsLayout() {
  const insets = useSafeAreaInsets();
  return (
    <Tabs
      screenOptions={{
        headerShown: false,
        tabBarActiveTintColor: colors.primary,
        tabBarInactiveTintColor: colors.onSurfaceVariant,
        tabBarLabelStyle: typography.labelSm,
        // A custom height replaces the default one, home-indicator inset included: add it back.
        tabBarStyle: {
          height: barHeight + insets.bottom,
          backgroundColor: colors.surfaceContainer,
          borderTopColor: colors.outlineVariant,
        },
      }}
    >
      {tabs.map(tab => (
        <Tabs.Screen
          key={tab.name}
          name={tab.name}
          options={{ title: tab.title, tabBarIcon: ({ color }) => <Icon name={tab.icon} color={color} /> }}
        />
      ))}
    </Tabs>
  );
}
