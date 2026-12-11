const pad = (n: number) => String(n).padStart(2, '0');

/** Local calendar date as yyyy-MM-dd (toISOString would give the UTC date). */
export function localDate(d: Date): string {
  return `${d.getFullYear()}-${pad(d.getMonth() + 1)}-${pad(d.getDate())}`;
}

/** Local wall-clock time as yyyy-MM-ddTHH:mm, the format of datetime-local inputs. */
export function localDateTime(d: Date): string {
  return `${localDate(d)}T${pad(d.getHours())}:${pad(d.getMinutes())}`;
}

/** Local wall-clock time as yyyy-MM-ddTHH:mm:ss, with no zone, to match stored event times. */
export function localDateTimeSeconds(d: Date): string {
  return `${localDateTime(d)}:${pad(d.getSeconds())}`;
}
