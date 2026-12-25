import { Alert } from 'react-native';

/** Asks before a destructive action. Native: an alert; the PWA uses confirm.web.ts. */
export function confirm(question: string): Promise<boolean> {
  return new Promise(resolve => Alert.alert(question, undefined, [
    { text: 'Cancelar', style: 'cancel', onPress: () => resolve(false) },
    { text: 'Aceptar', style: 'destructive', onPress: () => resolve(true) },
  ]));
}
