## Context

- The web SPA (`src/Refugio.Web/ClientApp`, React 18 + Vite + Tailwind) is desktop only. It reaches the API with relative `/api/*` calls, the HttpOnly auth cookie (SameSite Strict in Production) and a double-submit CSRF header (`api/client.ts`).
- Production runs on a Raspberry Pi: Kestrel on `localhost:5110` behind an HTTPS reverse proxy, built by `deploy/build-pi.ps1`. Kestrel serves `wwwroot` and `ClientApp/dist` with an `index.html` fallback.
- The production CSP allows no inline script or style (`WebApplicationExtensions.cs`).
- The owner knows React Native best, so the mobile client is Expo, exported for the web only.

## Goals / Non-Goals

**Goals:**
- Phone-sized PWA with full functional parity, installable on iOS and Android.
- One source of truth for DTOs, labels, formatting and API calls.
- No change to the API, the auth model or the web SPA's behaviour.

**Non-Goals:**
- Native iOS or Android builds. Web-only APIs may be used when they are simpler.
- Offline use, service worker, push notifications.
- Tablet layouts (tablets keep the web SPA).
- Redesigning the web SPA.

## Decisions

### D1. Expo (React Native) exported for the web
Expo SDK (latest) with Expo Router; `web.output: "single"` and `experiments.baseUrl: "/m"`. Routes mirror the SPA paths (`app/dogs/[id].tsx` → `/m/dogs/5`).
- Alternative: React + Vite + vite-plugin-pwa reusing the SPA wholesale. It would reuse more code, but the owner chose the stack they know best.
- Alternative: React Navigation. Expo Router gives real URLs and the browser back button for free.

### D2. Code lives in `src/Refugio-PWA`, same repo
Contracts and clients change in one commit. The folder is a standalone npm project (its own `package.json`), not a workspace: the SPA's install stays untouched.

### D3. Shared modules imported from the SPA, not copied
`tsconfig.json` path alias `@shared/*` → `../Refugio.Web/ClientApp/src/*`. `metro.config.js` adds that folder to `watchFolders`. Only `types.ts`, `labels.ts`, `format.ts`, `dates.ts`, the form rules `dogForm.ts` and `taxLines.ts`, and `api/*.ts` are imported; they use only `fetch`, `FormData` and `Response`, which react-native-web supports.
- Alternative: copies. Zero coupling, but contracts would drift silently.
- `check:all` (root of the PWA: runs `tsc --noEmit` and `vitest run` in ClientApp, then `tsc --noEmit` and `jest` in the PWA) guards both clients. A Jest guard test (`__tests__/shared-imports-test.ts`) fails when a shared module imports anything but another shared module, which keeps `react-dom` and `react-router-dom` out. ESLint was rejected for this: a lint config in the PWA does not reach files outside its folder.

### D4. Styling with `StyleSheet` and a `theme.ts`
`src/theme.ts` exports the MD3 tokens (`colors.primary`, `colors.surfaceContainer`, …) with the same values as `ClientApp/tailwind.config.js`. Screens use `StyleSheet.create` only. A Jest test reads `tailwind.config.js` and asserts every token in `theme.ts` matches, so the two palettes cannot drift.
- Alternative: NativeWind. Familiar classes, but an extra Babel/Metro layer that trails Expo releases. Rejected for maximum RN compatibility.

### D5. Same origin, `/m`, served by Kestrel
`build-pi.ps1` runs `npx expo export --platform web` in `src/Refugio-PWA` and copies `dist/` into the publish folder's `wwwroot/m`. `MapShelterEndpoints` maps `/m/{**path}` to `wwwroot/m/index.html` before the SPA fallback. The cookie, CSRF and `connect-src 'self'` work unchanged.
- Alternative: separate origin. It would need CORS with credentials, `SameSite=None` and CSP changes.

### D6. Phone redirect middleware by User-Agent
A middleware before `UseStaticFiles` answers 302 to `/m{path}{query}` when all hold: method GET, `Accept` contains `text/html`, the path has no file extension, the path is not under `/api` or `/m`, and the User-Agent contains `Mobi`. The `text/html` + no-extension rule keeps image paths that share the `/dogs` prefix out of the redirect. iPadOS reports a desktop UA, so tablets stay on the web.
- Alternative: client-side `matchMedia` in the SPA. Rejected: it loads the whole SPA first and changes web code.

### D7. Manifest, no service worker
`public/manifest.webmanifest` (name "Refugio", `display: standalone`, `start_url` and `scope` `/m/`), icons 192/512 and `apple-touch-icon` drawn by `scripts/generate-icons.ps1` (white paw on `primary`, the web login's mark) and committed. `wwwroot/favicon.png` is only 32 px, too small to scale; it stays the favicon. The `react-native-web` root reset moves from Expo's inline `<style>` to `public/reset.css`. Linked from a custom `public/index.html`. Chrome and Safari install from the manifest alone.

### D8. CSP: prove first, relax only styles, only on /m
Proven by `e2e/login.e2e.ts` under the production CSP: text rendered unstyled and Chromium reported "Applying inline style violates … style-src". Root cause: react-native-web creates one **empty** `<style>` element and fills it through CSSOM (`insertRule`), which CSP does not govern; React sets `style` props through CSSOM as well. So `/m` responses send `style-src 'self' 'sha256-47DEQpj8HBSa+/TImW+5JCeuQeRkm5NMpJWZG3hSuFU=' https://fonts.googleapis.com`: the hash of the empty string admits only an empty `<style>`, far stricter than `'unsafe-inline'`. Expo's reset `<style>` moved to `public/reset.css`. `script-src` never changes. `PwaCspTests` pins the policy for `/`, `/api` and `/m`.

### D9. Photo capture with `expo-image-picker`
"Hacer foto" calls `launchCameraAsync`; "Elegir de la galería" calls `launchImageLibraryAsync({ allowsMultipleSelection: true })`. On the web both resolve to `File`/blob URIs; the screen appends them to a `FormData` and calls the shared `upload()`. The logo uses the library picker with a PNG check. Photos render with React Native's `Image`, not `expo-image`: `expo-image` injects an inline `<style>` element that the production CSP blocks.

### D10. Phone layouts
- Dogs: `FlatList` with `onEndReached` loading the next `/api/dogs/paged` page; filters reset to page 1.
- Adopciones: horizontal row of stage chips with counts, vertical `FlatList` of the selected stage; advance/reject on each card.
- Calendario: week strip of seven days, day agenda below, arrows calling the events API with the week's from/to.
- Fondos: segmented control for Donaciones / Gastos / Objetivos / Resumen.
- Downloads: plain links to the export and backup endpoints (`Linking.openURL` on the web); the browser handles the file (iOS shows the share sheet).

### D11. Dev loop
`npx expo start --web` on port 8081. `metro.config.js` `server.enhanceMiddleware` proxies `/api`, `/branding`, `/uploads` and photo paths to `http://localhost:5110`, so the browser stays same-origin, as Vite does for the SPA. The existing "Mobile" CORS policy is not needed.

### D12. Tests
- Jest + `jest-expo` (web preset) + `@testing-library/react-native` per screen, with the shared API modules mocked at the `@shared/api/*` boundary.
- Playwright smoke tests against the exported build served by the .NET app, iPhone and Pixel device profiles: one per tab plus login.
- .NET integration tests for redirect, `/m` fallback and CSP.

## Risks / Trade-offs

- [react-native-web needs inline styles under the strict CSP] → D8: prove with a test, relax `style-src` on `/m` only.
- [Metro resolving files outside the project root] → `watchFolders` plus a first-step test that imports `@shared/types` and `@shared/format` in Jest and in an export build.
- [React 19 in Expo vs React 18 in the SPA] → shared modules import no React; the rule in D3 enforces it.
- [`Mobi` misses some phones or catches odd devices] → acceptable; any device can open `/` or `/m` directly.
- [iOS standalone PWA download handling] → covered by a manual check on a real iPhone in the Fondos increment.
- [Parity drift as the web gains features] → each web feature change must name the PWA screen in its tasks; `check:all` catches contract breakage, not missing screens.

## Migration Plan

Additive. Deploy order: the PWA build and `/m` serving first (unreachable unless typed), then the redirect middleware once parity is complete. Rollback: remove the redirect middleware; `/m` can stay.

## Open Questions

- Does react-native-web run under the current CSP? Answered by the first increment's test.
