import { Pressable, StyleSheet, Text, View } from 'react-native';
import type { DogPhotoDto } from '@shared/types';
import { Card } from '@/components/card';
import { DogPhoto } from '@/components/dog-photo';
import { Icon } from '@/components/icon';
import type { PhotoSource } from '@/screens/dogs/photo-picker';
import { colors, radius, spacing, typography } from '@/theme';

interface Props {
  photos: DogPhotoDto[];
  canRemove: boolean;
  onAdd: (source: PhotoSource) => void;
  onMakeDefault: (photoId: number) => void;
  onRemove: (photoId: number) => void;
}

/** The web gallery for touch: no hover, so each photo shows its actions under it. */
export function Gallery({ photos, canRemove, onAdd, onMakeDefault, onRemove }: Props) {
  return (
    <Card title="Galería de fotos">
      <View style={styles.sources}>
        <Source icon="photo_camera" label="Hacer foto" onPress={() => onAdd('camera')} />
        <Source icon="photo_library" label="Elegir de la galería" onPress={() => onAdd('library')} />
      </View>
      {photos.length === 0 ? <Text style={styles.empty}>Sin fotos todavía.</Text> : (
        <View style={styles.grid}>
          {photos.map(p => (
            <View key={p.id} style={styles.item}>
              <View accessible accessibilityLabel={p.isDefault ? 'Foto predeterminada' : 'Foto'}
                style={[styles.frame, p.isDefault && styles.defaultFrame]}>
                <DogPhoto url={p.url} size={96} />
              </View>
              <View style={styles.actions}>
                {p.isDefault ? <Text style={styles.defaultLabel}>Predeterminada</Text> : (
                  <Action icon="star_outline" label="Hacer predeterminada" color={colors.primary} onPress={() => onMakeDefault(p.id)} />
                )}
                {canRemove ? <Action icon="delete" label="Eliminar foto" color={colors.error} onPress={() => onRemove(p.id)} /> : null}
              </View>
            </View>
          ))}
        </View>
      )}
    </Card>
  );
}

function Source({ icon, label, onPress }: { icon: string; label: string; onPress: () => void }) {
  return (
    <Pressable accessibilityRole="button" accessibilityLabel={label} style={styles.source} onPress={onPress}>
      <Icon name={icon} size={20} color={colors.onPrimary} />
      <Text style={styles.sourceLabel}>{label}</Text>
    </Pressable>
  );
}

function Action({ icon, label, color, onPress }: { icon: string; label: string; color: string; onPress: () => void }) {
  return (
    <Pressable accessibilityRole="button" accessibilityLabel={label} onPress={onPress} hitSlop={8} style={styles.action}>
      <Icon name={icon} size={20} color={color} />
    </Pressable>
  );
}

const styles = StyleSheet.create({
  sources: { flexDirection: 'row', gap: spacing.base },
  source: {
    flex: 1, flexDirection: 'row', alignItems: 'center', justifyContent: 'center', gap: spacing.xs,
    backgroundColor: colors.primary, borderRadius: radius.lg, padding: spacing.sm,
  },
  sourceLabel: { ...typography.labelSm, color: colors.onPrimary },
  empty: { ...typography.bodySm, color: colors.onSurfaceVariant, textAlign: 'center', paddingVertical: spacing.md },
  grid: { flexDirection: 'row', flexWrap: 'wrap', gap: spacing.sm },
  item: { alignItems: 'center', gap: spacing.xs },
  frame: { borderRadius: radius.lg + 2, borderWidth: 2, borderColor: 'transparent' },
  defaultFrame: { borderColor: colors.primary },
  actions: { flexDirection: 'row', gap: spacing.sm, minHeight: 32, alignItems: 'center' },
  action: { padding: spacing.xs },
  defaultLabel: { ...typography.labelSm, color: colors.primary },
});
