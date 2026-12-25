import { ActivityIndicator, StyleSheet, View } from 'react-native';
import { colors } from '@/theme';

export function Loading() {
  return (
    <View style={styles.page}>
      <ActivityIndicator size="large" color={colors.primary} />
    </View>
  );
}

const styles = StyleSheet.create({ page: { flex: 1, justifyContent: 'center', backgroundColor: colors.background } });
