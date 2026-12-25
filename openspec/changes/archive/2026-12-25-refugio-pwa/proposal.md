## Why

Volunteers work on their feet, in kennels and at adoption visits, with a phone in hand. The React SPA is desktop only (fixed `w-64` sidebar, `ml-64` content, desktop mockups), so on a phone it is unusable. A phone-sized, installable version with the same functionality lets them do their work where it happens.

## What Changes

- New Expo (React Native) app in `src/Refugio-PWA`, exported for the web only and served as an installable PWA at `/m` by the same .NET app (same origin).
- Full functional parity with the web SPA: every page, Manager-only pages, CSV exports and DB backup download. Decorative web elements (fake TopBar search, inert notifications bell) are not ported.
- Phone layout: bottom tabs Inicio, Perros, Adopciones, Fondos and Más; infinite scroll for Dogs; stage chips plus vertical list for the adoption pipeline; week strip plus day agenda for the calendar.
- New on mobile only: Dog photos and Expense receipts can be taken with the camera as well as picked from storage. The logo stays storage-only (PNG).
- Phone browsers are redirected by User-Agent from any SPA path to the same path under `/m`. Tablets and desktops keep the web SPA.
- Web manifest only, no service worker: installable, not usable offline.
- The PWA imports the SPA's `types.ts`, `labels.ts`, `format.ts`, `dates.ts` and `api/*.ts`: one source of truth for the wire contract. A single `check:all` command type-checks and tests both clients.
- `deploy/build-pi.ps1` exports the PWA into `wwwroot/m`; Kestrel falls back to `/m/index.html` for `/m/*`.

## Capabilities

### New Capabilities

- `mobile-app-shell`: the PWA at `/m`: install manifest, login and logout, session handling, bottom-tab and "Más" navigation, role-based visibility, CSP compliance.
- `mobile-redirect`: User-Agent redirect of phone navigations to `/m`, keeping path and query.
- `mobile-feature-parity`: every SPA page available on the phone, with the phone-specific layouts for Dogs, Adoptions and Calendar.
- `mobile-photo-capture`: camera capture alongside storage pick for Dog photos and Expense receipts.
- `shared-client-contracts`: the PWA reuses the SPA's contract and API modules; `check:all` guards both clients.

### Modified Capabilities

*(none: no existing spec in `openspec/specs/`; the API and the web SPA behave as before)*

## Impact

- New: `src/Refugio-PWA/` (Expo app, Jest + RNTL tests, Playwright smoke tests).
- `src/Refugio.Web/Extensions/WebApplicationExtensions.cs`: phone redirect middleware, `/m` static files and fallback, possibly a `/m`-only `style-src 'unsafe-inline'`.
- `deploy/build-pi.ps1`: Expo web export into `wwwroot/m`.
- `src/Refugio.Web/ClientApp/`: no behaviour change; its shared modules gain a second consumer.
- `tests/Refugio.Tests.Integration`: redirect, fallback and CSP tests.
- Dependencies: Expo SDK (latest), Expo Router, react-native-web, expo-image-picker, jest-expo, @testing-library/react-native, Playwright.
