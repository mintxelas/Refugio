/** The web's amount check: a number above 0 (its number input gives NaN for anything else). */
export const isPositiveAmount = (text: string) => parseFloat(text) > 0;

/** Where an edit returns: the Fondos segment it belongs to, as the web's /funds?tab=… */
export const fundsTab = (tab: 'donations' | 'expenses' | 'goals') => ({ pathname: '/funds', params: { tab } }) as const;
