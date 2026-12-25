import { Image, StyleSheet, View } from 'react-native';
import { Icon } from '@/components/icon';
import { colors, radius } from '@/theme';

/**
 * The dog's photo, or the paw the web shows when it has none. React Native's Image, not expo-image:
 * expo-image injects an inline <style> element that the production CSP blocks.
 */
export function DogPhoto({ url, size }: { url: string | null; size: number }) {
  return (
    <View style={[styles.box, { width: size, height: size }]}>
      {url
        ? <Image source={{ uri: url }} style={StyleSheet.absoluteFill} resizeMode="cover" accessibilityIgnoresInvertColors />
        : <Icon name="pets" size={size / 2} color={colors.onSurfaceVariant} />}
    </View>
  );
}

const styles = StyleSheet.create({
  box: {
    borderRadius: radius.lg, overflow: 'hidden', backgroundColor: colors.surfaceContainer,
    alignItems: 'center', justifyContent: 'center',
  },
});
