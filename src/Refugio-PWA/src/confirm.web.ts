/** The web's window.confirm, as the SPA asks: react-native-web has no Alert. */
export function confirm(question: string): Promise<boolean> {
  return Promise.resolve(window.confirm(question));
}
