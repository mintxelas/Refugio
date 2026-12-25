# mobile-feature-parity Specification

## Purpose
The phone PWA offers every feature of the web SPA, laid out for a phone screen.

## Requirements

### Requirement: Every SPA page has a PWA screen
The PWA SHALL offer every page of the web SPA, at the same path under `/m`, with the same operations, validation messages, role restrictions and API calls: Inicio, Perros, Check in, Dog detail, Dog edit with Dog photos, Medical record edit, Medication edit, Salud, Urgent medications, Adopciones, Adoption edit, Calendario, Event edit, Fondos (donations, expenses, goals, summary), Donation edit, Expense edit with tax lines and receipts, Goal edit, Informes, Cambiar contraseña, Voluntarios, Volunteer edit, Eliminados and Ajustes. The fake TopBar search and the inert notifications bell SHALL NOT be ported.

#### Scenario: Check in a Dog
- **WHEN** a user completes the Check in form, Arrival date included, and saves
- **THEN** the PWA calls the same endpoint as the web and opens the new Dog

#### Scenario: Volunteer cannot reach a Manager screen
- **WHEN** a Volunteer opens `/m/settings` directly
- **THEN** the PWA shows no Settings content, as the web does

#### Scenario: Server validation message
- **WHEN** the API answers 400 or 409 with a reason
- **THEN** the PWA shows that reason on the screen

### Requirement: Downloads work on the phone
The PWA SHALL offer the adoptions, donations and expenses CSV exports and, for Managers, the DB backup, through the same endpoints as the web.

#### Scenario: CSV export
- **WHEN** a Manager taps the donations export
- **THEN** the browser receives the CSV from `/api/export/donations`

### Requirement: Dogs list scrolls infinitely
The Dogs screen SHALL load `/api/dogs/paged` page by page as the user scrolls, keeping the web's search and status filters.

#### Scenario: Next page loads
- **WHEN** the user scrolls to the end of the loaded Dogs and more exist
- **THEN** the next page is requested and appended

#### Scenario: Filter resets the list
- **WHEN** the user changes the search text
- **THEN** the list restarts from page 1

### Requirement: Adoption pipeline as stage chips and a vertical list
The Adopciones screen SHALL show one chip per adoption stage with its count, and below it a vertical list of the selected stage. Each card SHALL offer the advance and reject actions the web kanban offers.

#### Scenario: Pick a stage
- **WHEN** the user taps a stage chip
- **THEN** only adoptions in that stage are listed

#### Scenario: Advance from the card
- **WHEN** a Manager advances an adoption from its card
- **THEN** the adoption moves to the next stage and both chip counts update

### Requirement: Calendar as week strip and day agenda
The Calendario screen SHALL show the seven days of the current week, the events of the selected day below, and arrows to move one week back or forward.

#### Scenario: Pick a day
- **WHEN** the user taps Thursday in the week strip
- **THEN** Thursday's events are listed, in local time

#### Scenario: Next week
- **WHEN** the user taps the forward arrow
- **THEN** the strip shows the next week and loads its events with the from/to filter
