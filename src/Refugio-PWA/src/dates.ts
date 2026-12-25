/** A stored date as the web shows it (`toLocaleDateString`), in the UI's es-ES. */
export const shortDate = (value: string) => new Date(value).toLocaleDateString('es-ES');
