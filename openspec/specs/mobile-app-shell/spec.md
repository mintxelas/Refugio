# mobile-app-shell Specification

## Purpose
The phone PWA served at /m: serving, install, login, navigation, language and CSP.

## Requirements

### Requirement: PWA served at /m on the same origin
The .NET app SHALL serve the exported PWA under `/m`. Any GET to `/m/*` that matches no file SHALL return `/m/index.html`. The PWA SHALL call the API with the same relative `/api/*` paths as the web SPA.

#### Scenario: Deep link into the PWA
- **WHEN** a browser requests `/m/dogs/5`
- **THEN** the server returns `/m/index.html` with status 200 and the PWA shows the Dog's detail

#### Scenario: Static asset
- **WHEN** a browser requests an exported asset under `/m/_expo/`
- **THEN** the server returns the file, not `index.html`

### Requirement: Installable without a service worker
The PWA SHALL ship a web manifest named "Refugio" with `display: standalone`, `start_url` and `scope` `/m/`, and 192 px and 512 px icons, plus an `apple-touch-icon`. The PWA SHALL NOT register a service worker.

#### Scenario: Manifest is linked
- **WHEN** a browser loads `/m/`
- **THEN** the page links `/m/manifest.webmanifest` and the manifest lists both icon sizes

#### Scenario: No service worker
- **WHEN** the PWA has loaded
- **THEN** `navigator.serviceWorker.getRegistrations()` returns an empty list

### Requirement: Login and session
The PWA SHALL use the same cookie login as the web SPA (`POST /api/auth/login`, `GET /api/auth/me`, `POST /api/auth/logout`). An unauthenticated user SHALL see only the login screen. A 401 from any call SHALL send the user to the login screen.

#### Scenario: Successful login
- **WHEN** an Active volunteer enters valid credentials
- **THEN** the PWA shows Inicio

#### Scenario: Expired session
- **WHEN** an API call returns 401
- **THEN** the PWA shows the login screen

#### Scenario: Logout
- **WHEN** the user taps "Cerrar sesión" in Más
- **THEN** the session cookie is cleared and the login screen shows

### Requirement: Bottom-tab navigation
The PWA SHALL show bottom tabs Inicio, Perros, Adopciones, Fondos and Más. Más SHALL list Salud, Calendario, Informes, Cambiar contraseña and Cerrar sesión for every user, and Voluntarios, Eliminados and Ajustes for Managers only.

#### Scenario: Volunteer sees no Manager entries
- **WHEN** a user with Role Volunteer opens Más
- **THEN** Voluntarios, Eliminados and Ajustes are not listed

#### Scenario: Manager sees all entries
- **WHEN** a user with Role Manager opens Más
- **THEN** Voluntarios, Eliminados and Ajustes are listed

### Requirement: Spanish UI
Every PWA text SHALL be Spanish (es-ES). Enum labels, money and dates SHALL go through the shared `labels.ts`, `formatEuro` and `localDate` / `localDateTime`.

#### Scenario: Money display
- **WHEN** a Donation of 12.5 is shown
- **THEN** it reads as `formatEuro` renders it on the web

### Requirement: CSP compliance
The PWA SHALL run under the production CSP without `script-src` relaxation. For `/m` responses only, `style-src` SHALL add the SHA-256 hash of the empty string, which admits the empty `<style>` element react-native-web fills through CSSOM. `'unsafe-inline'` SHALL NOT be used.

#### Scenario: Web SPA CSP unchanged
- **WHEN** a browser requests `/` in Production
- **THEN** the CSP header is exactly the current one

#### Scenario: No inline scripts in the PWA shell
- **WHEN** `/m/index.html` is inspected
- **THEN** it contains no inline `<script>` content
