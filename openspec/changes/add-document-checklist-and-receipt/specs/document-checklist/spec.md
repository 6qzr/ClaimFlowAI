# Spec Delta

## Purpose

Defines the combined document checklist a customer sees after confirming their claim components, and how files are uploaded, limited, versioned, replaced and protected.

## ADDED Requirements

### Requirement: Combined checklist from confirmed components
When a claim enters Documents pending, the system SHALL compute one checklist from its confirmed components and the configured document rules. A document type required by several components SHALL appear once, with the largest minimum and the smallest maximum file count. (Assignment 4: Document collection; BR-DOC-01; QA: Multiple damage components)

#### Scenario: Shared documents asked once
- **WHEN** the confirmed components are Own vehicle damage and Windscreen
- **THEN** vehicle registration and damage photographs each appear once, alongside the incident or police report, the driving licence and the repair estimate

#### Scenario: Checklist of another customer's claim
- **WHEN** a customer requests the checklist of a claim outside their session scope
- **THEN** the system responds as if the claim does not exist

### Requirement: Upload within configured limits
The system SHALL accept PDF, JPEG and PNG files for a checklist item, checking the type from the file content, the configured size per file, files per claim and the item's file count, and SHALL reject anything else with a reason naming the limit. (Assignment 4: Upload and analysis; BR-DOC-02; QA: Checklist, invalid/valid uploads, verification pending)

#### Scenario: Renamed executable
- **WHEN** a customer uploads `photo.jpg` whose content is not a JPEG image
- **THEN** the upload is rejected with `unsupported_file_type` and nothing is stored

#### Scenario: Too large
- **WHEN** a customer uploads a 12 MB PDF and the limit is 10 MB
- **THEN** the upload is rejected with `file_too_large` naming the 10 MB limit

#### Scenario: Arabic file name
- **WHEN** a customer uploads `تقرير الشرطة.pdf`
- **THEN** the file is stored under a generated key and the original name is kept, as written, for display

### Requirement: Versions and replacement
The system SHALL keep every uploaded file as a version of its document with its type, size, checksum, uploader and upload time. Replacing a document SHALL add a new current version, keep the earlier ones for staff, and restart the document's analysis. (Assignment 4: Upload and analysis; QA: Unreadable or mismatched document)

#### Scenario: Replacement
- **WHEN** a customer replaces a damage photograph marked needs replacement
- **THEN** the new file becomes version 2 and is analysed, and version 1 stays visible to staff only

### Requirement: Private file storage and access
Files SHALL be stored outside the database in private storage, never at a public address. File content SHALL be served only through the API to the claim's customer and to staff whose role allows the claim. (Assignment 4: Upload and analysis; Project context: Security; QA: Unauthorized access or embedded prompt)

#### Scenario: Supervisor opens evidence
- **WHEN** the supervisor assigned to a received claim opens a document
- **THEN** the API returns the current version's content

#### Scenario: Another customer's file
- **WHEN** a customer requests a file of a claim outside their session scope
- **THEN** the system responds as if the file does not exist and logs no file content
