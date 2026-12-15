# Implementation Plan: Document Upload and Management

**Branch**: `001-document-upload-management` | **Date**: 2026-12-15 | **Spec**: [spec.md](spec.md)
**Input**: Feature specification from `/specs/001-document-upload-management/spec.md`

## Summary

Add secure document upload, organization, search, preview/download, metadata maintenance, sharing, project/task integration, dashboard visibility, and administrator reporting to the existing Blazor Server application. The implementation will preserve the current Models/Data/Services/Pages architecture, use EF Core and SQL Server LocalDB for metadata, use a local filesystem implementation behind `IFileStorageService`, validate MIME type and content signatures, and isolate malware scanning behind `IMalwareScanner` with durable retry for transient scanner outages. Authorization remains in the service layer and is enforced by authenticated endpoints and pages.

## Technical Context

**Language/Version**: C# on the target framework declared by `ContosoDashboard/ContosoDashboard.csproj` (`net11.0`)  
**Primary Dependencies**: ASP.NET Core Blazor Server, EF Core 8 SQL Server provider, Bootstrap 5.3, existing cookie-based mock authentication  
**Storage**: SQL Server LocalDB for metadata; local filesystem outside `wwwroot` for file bytes; replaceable storage abstraction for future cloud migration  
**Testing**: xUnit-based unit/integration tests plus bUnit component tests; EF Core SQLite or a test database for persistence tests; fake storage/scanner implementations for deterministic tests  
**Target Platform**: Windows development workstation with SQL Server LocalDB and a local malware scanner executable/service  
**Project Type**: Single ASP.NET Core web application with Razor Pages and Blazor Server components  
**Performance Goals**: Uploads up to 25 MB within 30 seconds; document pages and search within 2 seconds for up to 500 documents; previews within 3 seconds; pages capped at 50 items  
**Constraints**: Offline core workflows; no cloud SDK dependency; authenticated operations; generated storage identifiers; maximum 25 MB per file; stable pagination; non-production mock authentication explicitly documented  
**Scale/Scope**: Training application; expected document volume is hundreds to low thousands, with one user or small project team per operation

## Constitution Check

*GATE: Must pass before Phase 0 research. Re-check after Phase 1 design.*

| Gate | Status | Evidence |
|---|---|---|
| I. Training-first/offline operation | Pass | LocalDB, local filesystem, and a local scanner are the only runtime dependencies; no cloud SDK is introduced. |
| II. Layered architecture | Pass | Models, EF Core data access, services, and Blazor/Razor presentation remain separate; storage and scanner dependencies are interfaces. |
| III. Security and authorization | Pass | Every document operation is authorized in the service and endpoint/page layers; access uses ownership, project membership, explicit share, department team, or administrator audit scope. |
| IV. Testable behavior | Pass | The plan defines unit, integration, component, authorization, rollback, retry, and reporting tests. Existing repository has no test project, so one will be introduced in implementation. |
| V. Accessible, performant, maintainable UX | Pass | Existing Bootstrap 5.3 and Blazor patterns are retained; pagination and indexed queries support stated targets; feedback and keyboard/screen-reader behavior are covered by component tests. |
| Technical constraints | Pass | `net11.0` remains unchanged; EF Core remains the persistence technology; integer keys and text categories are retained; storage paths are generated and portable. |
| Workflow/quality gates | Pass | Plan identifies affected layers, data changes, security controls, migration implications, tests, and validation commands. |

**Post-design re-check**: Pass. The Phase 1 model, contracts, and quickstart preserve the constitution's offline architecture, interface boundaries, security rules, testability, accessibility, and maintainability requirements. No exception is required.

## Project Structure

### Documentation (this feature)

```text
specs/001-document-upload-management/
├── plan.md
├── research.md
├── data-model.md
├── quickstart.md
├── contracts/
│   └── openapi.yaml
└── tasks.md              # Created by /speckit.tasks, not by /speckit.plan
```

### Source Code (repository root)

```text
ContosoDashboard/
├── Data/
│   └── ApplicationDbContext.cs
├── Models/
│   ├── Document.cs
│   ├── DocumentActivity.cs
│   ├── DocumentShare.cs
│   ├── DocumentTag.cs
│   └── DocumentTask.cs
├── Services/
│   ├── DocumentService.cs
│   ├── DocumentAuthorizationService.cs
│   ├── IFileStorageService.cs
│   ├── LocalFileStorageService.cs
│   ├── IMalwareScanner.cs
│   ├── LocalMalwareScanner.cs
│   └── MalwareScanRetryWorker.cs
├── Pages/
│   ├── Documents.razor
│   ├── DocumentDetails.razor
│   ├── SharedDocuments.razor
│   ├── DocumentActivity.razor
│   └── DocumentReports.razor
├── Endpoints/
│   └── DocumentEndpoints.cs
└── wwwroot/
    └── css/site.css

ContosoDashboard.Tests/
├── Unit/
├── Integration/
└── Components/
```

**Structure Decision**: Keep the existing single-project Blazor Server layout and add feature-specific models, services, endpoints, and pages within the existing folders. Add a separate test project rather than introducing a new application tier. The endpoint layer is limited to authenticated HTTP operations that Blazor cannot perform safely or directly, especially file download/preview and multipart upload.

## Implementation Design

### Upload and scan workflow

1. Validate metadata, file size, declared MIME type, and content signature before storage.
2. Resolve the authenticated user and authorize personal, project, or task upload scope.
3. Generate a GUID-based storage key beneath `{userId}/{projectId-or-personal}/{guid}.{safe-extension}`.
4. Write the file through `IFileStorageService`.
5. Persist a pending document record and associations in a transaction. If persistence fails, delete the stored file and return a generic upload failure.
6. Submit the file to `IMalwareScanner`. A malware match rejects the upload, deletes the stored file and pending record, and records a security rejection outcome without exposing the document.
7. A timeout or unavailable scanner leaves the record in `PendingScan`, schedules retry, and exposes only the pending status to the uploader.
8. A successful scan atomically changes the record to `Passed` and makes it visible through authorized queries.
9. `MalwareScanRetryWorker` retries durable pending scans with bounded exponential backoff and persists the next retry time. A terminal scanner error is surfaced to the uploader and the document is removed rather than made accessible.

The storage and scanner interfaces are injected independently so tests can use fakes and future storage/scanner implementations can replace local adapters without changing `DocumentService`.

### Authorization

Authorization is enforced in `DocumentService` and repeated at each HTTP endpoint/page boundary. A document is readable when the requester is the owner, an administrator, a project manager/member for the associated project, a task participant for an associated task, a matching explicit user share, or a matching department share. TeamLead users may view/manage documents for users in their department in accordance with the existing role model. Mutation remains limited to the owner, authorized project manager, or authorized team lead for the applicable team; administrators have audit/report access rather than implicit metadata mutation.

All denied preview/download requests return the same generic 404 response as a missing document. The service must never return a document object before authorization succeeds.

### Persistence and migration

Add EF Core entities and indexes described in [data-model.md](data-model.md). Preserve integer primary keys and text category values. Project and task foreign keys use `SetNull` so deleting either object retains the document. Document and share delete behavior is explicit so document deletion removes shares and file bytes without leaving orphaned metadata.

The repository currently calls `EnsureCreated()` and has no migration history. Implementation must introduce a migration strategy and document the training reset/upgrade procedure. A clean training database can use the new migration; existing databases require a documented one-time reset because `EnsureCreated()` cannot add tables to an existing database. This is a migration limitation, not a production-ready schema-management pattern.

### UI and integration

- Add `/documents`, `/documents/{id}`, `/documents/shared-with-me`, `/document-activity`, and `/document-reports` pages.
- Add document controls to project details and task detail experiences; the task detail page currently has a placeholder, so the implementation should introduce a focused task details component rather than embedding document logic in unrelated pages.
- Add a document count and five-item recent-document widget to the dashboard.
- Use existing Bootstrap 5.3 markup, accessible labels, focus management, status announcements, and keyboard-operable actions.
- Use `InputFile`, copy selected streams to a bounded `MemoryStream`, clear the browser-file reference, and reset the component with `@key` after completion as specified by the stakeholder document.

### Validation and test strategy

- Unit tests: MIME/signature validation, metadata validation, authorization decisions, pagination ordering, share atomicity, and filename/path safety.
- Integration tests: upload commit/rollback, scan retry, file deletion, project/task deletion, search authorization, and activity/report queries.
- Component tests: upload progress/outcomes, inaccessible document handling, paging, and accessible controls.
- Contract tests: HTTP status/body behavior, multipart upload, generic 404, and authorized stream headers.
- Manual validation: run the application with LocalDB and a locally configured scanner, then exercise the scenarios in [quickstart.md](quickstart.md).

## Validation Commands

Run these commands from the repository root after implementation:

```powershell
dotnet restore
dotnet build ContosoDashboard.sln
dotnet test ContosoDashboard.sln
dotnet test ContosoDashboard.Tests/ContosoDashboard.Tests.csproj --filter "FullyQualifiedName~Document"
```

The plan assumes a solution is introduced or updated as part of implementation so the existing application and test project are built together.

## Complexity Tracking

> **Fill ONLY if Constitution Check has violations that must be justified**

No constitution violations require an exception. The new test project is a validation boundary, not a new application tier.
