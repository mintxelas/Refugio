import { Image, Pressable, StyleSheet, View } from 'react-native';
import type { ExpensePhotoDto } from '@shared/types';
import { Card } from '@/components/card';
import { Icon } from '@/components/icon';
import { PhotoSources } from '@/components/photo-sources';
import type { PhotoSource } from '@/photo-picker';
import { colors, radius, spacing } from '@/theme';

/** The expense's Justificantes: add by camera or gallery; a Manager removes them. */
export function Receipts({ photos, canRemove, onAdd, onRemove }: {
  photos: ExpensePhotoDto[];
  canRemove: boolean;
  onAdd: (source: PhotoSource) => void;
  onRemove: (photoId: number) => void;
}) {
  return (
    <Card title="Justificantes">
      <PhotoSources onAdd={onAdd} />
      <View style={styles.grid}>
        {photos.map(p => (
          <View key={p.id} style={styles.item}>
            <Image accessibilityLabel="Justificante" source={{ uri: p.url }} style={styles.photo} resizeMode="cover" />
            {canRemove ? (
              <Pressable accessibilityRole="button" accessibilityLabel="Eliminar foto" hitSlop={8} onPress={() => onRemove(p.id)}>
                <Icon name="delete" size={20} color={colors.error} />
              </Pressable>
            ) : null}
          </View>
        ))}
      </View>
    </Card>
  );
}

const styles = StyleSheet.create({
  grid: { flexDirection: 'row', flexWrap: 'wrap', gap: spacing.sm },
  item: { alignItems: 'center', gap: spacing.xs },
  photo: { width: 96, height: 96, borderRadius: radius.lg },
});
