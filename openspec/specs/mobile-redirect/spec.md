# mobile-redirect Specification

## Purpose
Phones that open the web SPA are sent to the same page in the phone PWA.

## Requirements

### Requirement: Phones are redirected to /m
The server SHALL answer a GET navigation from a User-Agent containing `Mobi` with a 302 to the same path and query under `/m`. Requests to `/api/*`, `/m/*` and static files (uploads, photos, branding, SPA assets) SHALL NOT be redirected.

#### Scenario: Phone opens the root
- **WHEN** an iPhone Safari User-Agent requests `/`
- **THEN** the server answers 302 with `Location: /m/`

#### Scenario: Path and query are kept
- **WHEN** an Android Chrome phone User-Agent requests `/dogs?search=luna`
- **THEN** the server answers 302 with `Location: /m/dogs?search=luna`

#### Scenario: API is never redirected
- **WHEN** a phone User-Agent requests `/api/dogs`
- **THEN** the server answers the API call, not a redirect

#### Scenario: Photos are never redirected
- **WHEN** a phone User-Agent requests a Dog photo URL
- **THEN** the server returns the image

### Requirement: Tablets and desktops keep the web SPA
A User-Agent without `Mobi` SHALL NOT be redirected. A non-phone browser that opens `/m` SHALL NOT be redirected back.

#### Scenario: iPad
- **WHEN** an iPadOS Safari User-Agent (desktop-class, no `Mobi`) requests `/dogs`
- **THEN** the server serves the web SPA

#### Scenario: Desktop opens /m
- **WHEN** a desktop User-Agent requests `/m/`
- **THEN** the server serves the PWA
