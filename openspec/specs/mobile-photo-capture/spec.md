# mobile-photo-capture Specification

## Purpose
On the phone, Dog photos and receipts come from the camera or from storage.

## Requirements

### Requirement: Camera or storage for Dog photos and receipts
The Dog edit and Expense edit screens SHALL offer two buttons: "Hacer foto", which opens the camera, and "Elegir de la galería", which opens storage and allows several images. Both SHALL upload through the same multipart endpoints as the web.

#### Scenario: Take a Dog photo
- **WHEN** the user taps "Hacer foto" on Dog edit and takes a picture
- **THEN** the picture is uploaded as a Dog photo and appears in the gallery

#### Scenario: Pick several receipts
- **WHEN** the user taps "Elegir de la galería" on Expense edit and picks two images
- **THEN** both are uploaded as receipts

#### Scenario: Cancel the camera
- **WHEN** the user opens the camera and cancels
- **THEN** nothing is uploaded and the screen is unchanged

### Requirement: Logo stays storage-only
The Ajustes screen SHALL offer only a storage picker for the logo, limited to PNG.

#### Scenario: No camera for the logo
- **WHEN** a Manager opens Ajustes
- **THEN** there is no "Hacer foto" button for the logo

### Requirement: Web SPA unchanged
The web SPA SHALL keep its current file inputs, with no camera button.

#### Scenario: Desktop Dog edit
- **WHEN** a desktop user opens Dog edit on the web
- **THEN** the photo input is the existing one
