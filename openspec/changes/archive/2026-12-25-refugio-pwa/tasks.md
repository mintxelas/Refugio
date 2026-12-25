## 1. Skeleton, login and deploy at /m

- [x] 1.1 Scaffold Expo app (latest SDK, Expo Router, TypeScript) in `src/Refugio-PWA`; `web.output: "single"`, `experiments.baseUrl: "/m"`; Jest with `jest-expo` and RNTL; one passing smoke test
- [x] 1.2 `@shared/*` alias and Metro `watchFolders`; test that imports `@shared/format` and `@shared/types` passes in Jest and in `expo export --platform web`
- [x] 1.3 `check:all` script running SPA `tsc` + `vitest` and PWA `tsc` + `jest`; Jest guard test failing when a shared module imports a package
- [x] 1.4 `theme.ts` with MD3 tokens; test asserting it matches `ClientApp/tailwind.config.js`
- [x] 1.5 Metro dev proxy for `/api` and image paths to `localhost:5110`
- [x] 1.6 Auth context and login screen using `@shared/api/auth`; 401 sends to login; RNTL tests for success, failure and 401
- [x] 1.7 Manifest, generated icons, custom `index.html`; test that the export links the manifest and registers no service worker
- [x] 1.8 Kestrel `/m` static files and fallback; integration tests for deep link and asset
- [x] 1.9 Playwright: exported PWA under production CSP, iPhone and Pixel profiles; relax `style-src` for `/m` only if the test proves it is needed; integration tests pin the CSP for `/` and `/m`
- [x] 1.10 `build-pi.ps1` exports the PWA into `wwwroot/m`; verify the zip contains it

## 2. Tabs and Más

- [x] 2.1 Bottom tabs Inicio, Perros, Adopciones, Fondos, Más (placeholder screens); RNTL test of navigation
- [x] 2.2 Más list with role filtering, Cambiar contraseña screen and Cerrar sesión; tests for Volunteer and Manager
- [x] 2.3 Playwright smoke: login, visit each tab, logout

## 3. Perros

- [x] 3.1 Dogs list with infinite scroll over `/api/dogs/paged`, search and status filters; tests for next page and filter reset
- [x] 3.2 Dog detail; test
- [x] 3.3 Check in form (Arrival date mandatory); test
- [x] 3.4 Dog edit with photo gallery: default photo, remove, "Hacer foto" and "Elegir de la galería" via `expo-image-picker`; tests for upload and cancel
- [x] 3.5 Playwright smoke for Perros

## 4. Salud

- [x] 4.1 Salud screen; test
- [x] 4.2 Medical record edit and Medication edit; tests
- [x] 4.3 Urgent medications screen; test

## 5. Adopciones

- [x] 5.1 Stage chips with counts and vertical list; test for stage selection
- [x] 5.2 Advance and reject from the card, Manager rules as on the web; tests
- [x] 5.3 Adoption edit and Nueva solicitud (the web has both); tests
- [x] 5.4 Adoptions CSV download; test of the link
- [x] 5.5 Playwright smoke for Adopciones

## 6. Fondos

- [x] 6.1 Segmented Donaciones / Gastos / Objetivos / Resumen; tests
- [x] 6.2 Donation edit and Goal edit; tests
- [x] 6.3 Expense edit with tax lines and receipts (camera and gallery); tests
- [ ] 6.4 Donations and expenses CSV downloads; manual check on a real iPhone installed PWA
- [x] 6.5 Playwright smoke for Fondos

## 7. Calendario

- [x] 7.1 Week strip, day agenda, week arrows with from/to filter; tests
- [x] 7.2 Event edit; test

## 8. Inicio and Informes

- [x] 8.1 Inicio: dashboard KPIs and tasks; tests
- [x] 8.2 Informes: adoption conversion and shelter stay, with the year in the URL (upcoming visits live in Salud, as on the web); tests

## 9. Manager screens

- [x] 9.1 Voluntarios and Volunteer edit; tests including Volunteer role blocked
- [x] 9.2 Eliminados with restore and purge; tests
- [x] 9.3 Ajustes: name, phrase, PNG logo from storage only, backup download; tests

## 10. Phone redirect

- [x] 10.1 Redirect middleware by User-Agent (`Mobi`, GET, `Accept: text/html`, no extension, not `/api` or `/m`); integration tests for iPhone, Android, iPad, desktop, API and photo paths
- [x] 10.2 Final `check:all` and full Playwright run
- [ ] 10.3 Pi deploy (by the owner)
