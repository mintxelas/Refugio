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

/**
 * One picture from the gallery as the web's "Logo" field: the logo is never taken with the camera.
 * 'not-png' when the picture is not a PNG (the web's file input only offers PNG); null when cancelled.
 */
export async function pickLogo(): Promise<FormData | 'not-png' | null> {
  const result = await ImagePicker.launchImageLibraryAsync({ mediaTypes: ['images'], allowsMultipleSelection: false });
  const asset = result.canceled ? undefined : result.assets?.[0];
  if (!asset) return null;
  if ((asset.mimeType ?? asset.file?.type) !== 'image/png') return 'not-png';
  const form = new FormData();
  form.append('Logo', uploadPart(asset));
  return form;
}
