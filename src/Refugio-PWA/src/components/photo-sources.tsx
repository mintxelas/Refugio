import { Pressable, StyleSheet, Text, View } from 'react-native';
import { Icon } from '@/components/icon';
import type { PhotoSource } from '@/photo-picker';
import { colors, radius, spacing, typography } from '@/theme';

/** The two ways to add photos: the camera, or the phone's gallery. */
export function PhotoSources({ onAdd }: { onAdd: (source: PhotoSource) => void }) {
  return (
    <View style={styles.sources}>
      <Source icon="photo_camera" label="Hacer foto" onPress={() => onAdd('camera')} />
      <Source icon="photo_library" label="Elegir de la galería" onPress={() => onAdd('library')} />
    </View>
  );
}

function Source({ icon, label, onPress }: { icon: string; label: string; onPress: () => void }) {
  return (
    <Pressable accessibilityRole="button" accessibilityLabel={label} style={styles.source} onPress={onPress}>
      <Icon name={icon} size={20} color={colors.onPrimary} />
      <Text style={styles.label}>{label}</Text>
    </Pressable>
  );
}

const styles = StyleSheet.create({
  sources: { flexDirection: 'row', gap: spacing.base },
  source: {
    flex: 1, flexDirection: 'row', alignItems: 'center', justifyContent: 'center', gap: spacing.xs,
    backgroundColor: colors.primary, borderRadius: radius.lg, padding: spacing.sm,
  },
  label: { ...typography.labelSm, color: colors.onPrimary },
});
