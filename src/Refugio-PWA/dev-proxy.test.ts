import { isBackendPath } from './dev-proxy';

test.each([
  '/api/dogs',
  '/api/antiforgery/token',
  '/branding/logo.png',
  '/uploads/a.jpg',
  '/dogs/5/photo.jpg',
  '/expenses/3/receipt.webp',
])('%s goes to the .NET backend', url => {
  expect(isBackendPath(url)).toBe(true);
});

test.each([
  '/m',
  '/m/dogs/5',
  '/m/_expo/static/js/web/entry.js',
  '/index.bundle?platform=web',
  '/apiary',
])('%s stays with Metro', url => {
  expect(isBackendPath(url)).toBe(false);
});
