# shared-client-contracts Specification

## Purpose
The web SPA and the phone PWA share one wire contract and one check.

## Requirements

### Requirement: One source of truth for the wire contract
The PWA SHALL import `types.ts`, `labels.ts`, `format.ts`, `dates.ts` and `api/*.ts` from `src/Refugio.Web/ClientApp/src`. It SHALL NOT keep copies of DTO types, enum labels or API calls.

#### Scenario: No duplicated DTO
- **WHEN** the PWA source is searched for an interface named like a DTO in `types.ts`
- **THEN** none is declared in the PWA

### Requirement: Shared modules stay platform-neutral
The shared modules SHALL NOT import React DOM, React Router or browser-only globals beyond `fetch`, `FormData` and `Response`.

#### Scenario: Shared module imports a DOM-only package
- **WHEN** a shared module imports `react-router-dom`
- **THEN** `check:all` fails

### Requirement: One check guards both clients
A single `npm run check:all` command SHALL type-check and test the web SPA and the PWA. It SHALL fail when a change to a shared module breaks either client.

#### Scenario: Contract change breaks the PWA
- **WHEN** a DTO field used by a PWA screen is renamed in `types.ts`
- **THEN** `check:all` fails on the PWA type-check

#### Scenario: Web unaffected by the PWA
- **WHEN** `check:all` passes
- **THEN** the web SPA tests pass as before
