import { existsSync, readdirSync, readFileSync } from 'node:fs';
import path from 'node:path';

const publicDir = path.resolve(__dirname, '../public');
const html = readFileSync(path.join(publicDir, 'index.html'), 'utf8');
const manifest = JSON.parse(readFileSync(path.join(publicDir, 'manifest.webmanifest'), 'utf8'));

test('index.html links the manifest and the iOS icon', () => {
  expect(html).toContain('<link rel="manifest" href="/m/manifest.webmanifest"');
  expect(html).toContain('<link rel="apple-touch-icon" href="/m/apple-touch-icon.png"');
});

test('the manifest makes /m installable as Refugio', () => {
  expect(manifest).toMatchObject({
    name: 'Refugio', display: 'standalone', start_url: '/m/', scope: '/m/', lang: 'es-ES',
  });
  expect(manifest.icons.map((i: { sizes: string }) => i.sizes)).toEqual(['192x192', '512x512']);
  for (const icon of manifest.icons) expect(existsSync(path.join(publicDir, path.basename(icon.src)))).toBe(true);
});

test('no service worker is shipped or registered', () => {
  expect(html).not.toContain('serviceWorker');
  expect(readdirSync(publicDir).filter(f => /sw|worker/i.test(f))).toEqual([]);
});

test('index.html has no inline script or style (production CSP)', () => {
  expect(html).not.toMatch(/<script(?![^>]*\bsrc=)[^>]*>/);
  expect(html).not.toMatch(/<style/);
  expect(html).not.toMatch(/\sstyle="/);
});

test('index.html loads the icon font the Icon component draws with', () => {
  expect(html).toContain('https://fonts.googleapis.com/css2?family=Material+Symbols+Outlined');
});
