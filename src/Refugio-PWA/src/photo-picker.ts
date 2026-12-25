import * as ImagePicker from 'expo-image-picker';

export type PhotoSource = 'camera' | 'library';

/** The phone's camera or its gallery; null when the user cancels. The form field is the web's "Photos". */
export async function pickPhotos(source: PhotoSource): Promise<FormData | null> {
  const result = source === 'camera'
    ? await ImagePicker.launchCameraAsync({ mediaTypes: ['images'] })
    : await ImagePicker.launchImageLibraryAsync({ mediaTypes: ['images'], allowsMultipleSelection: true });
  if (result.canceled || !result.assets?.length) return null;
  const form = new FormData();
  for (const asset of result.assets) form.append('Photos', uploadPart(asset));
  return form;
}

/** In the browser the picker hands over the File itself; a native app sends a uri part. */
function uploadPart(asset: ImagePicker.ImagePickerAsset): Blob {
  return asset.file ?? ({ uri: asset.uri, name: asset.fileName ?? 'foto.jpg', type: asset.mimeType ?? 'image/jpeg' } as unknown as Blob);
}
