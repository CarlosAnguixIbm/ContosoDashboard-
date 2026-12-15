# Tasks: Document Upload and Management

**Input**: Design documents from `/specs/001-document-upload-management/`
**Prerequisites**: plan.md (required), spec.md (required for user stories), research.md, data-model.md, contracts/

**Tests**: The test project and all non-US1 test tasks are intentionally placed after the MVP phases. US1 is validated by the quickstart and build before test infrastructure is introduced.

**Organization**: Tasks are grouped by user story so each story can be implemented and validated independently.

## Format: `[ID] [P?] [Story] Description`

- **[P]**: Can run in parallel (different files, no dependencies)
- **[Story]**: Which user story this task belongs to (e.g., US1, US2, US3)
- Include exact file paths in descriptions

## Phase 1: Setup (Shared Infrastructure)

**Purpose**: Establish the smallest application and configuration baseline needed for the feature.

- [X] T001 Create `ContosoDashboard.sln` at repository root and add `ContosoDashboard/ContosoDashboard.csproj` to it.
- [X] T002 [P] Add document storage and scanner settings to `ContosoDashboard/appsettings.json` and `ContosoDashboard/appsettings.Development.json`, including `DocumentStorage:RootPath`, `MalwareScanning:ExecutablePath`, `MalwareScanning:Timeout`, and retry interval settings.
- [X] T003 [P] Add a document navigation entry to `ContosoDashboard/Shared/NavMenu.razor`.
- [X] T004 [P] Add shared document status and feedback styles to `ContosoDashboard/wwwroot/css/site.css`.

---

## Phase 2: Foundational (Blocking Prerequisites)

**Purpose**: Add only the infrastructure boundaries required by every document workflow.

**CRITICAL**: No user story work can begin until this phase is complete.

- [X] T005 Add `DocumentStorageOptions` and `MalwareScanningOptions` configuration classes in `ContosoDashboard/Services/DocumentOptions.cs`.
- [X] T006 Add `IFileStorageService` with generated-key write, read, delete, and existence operations in `ContosoDashboard/Services/IFileStorageService.cs`.
- [X] T007 Implement `LocalFileStorageService` with safe generated relative paths and a root outside `wwwroot` in `ContosoDashboard/Services/LocalFileStorageService.cs`.
- [X] T008 Add `IMalwareScanner` with typed transient and terminal scan outcomes in `ContosoDashboard/Services/IMalwareScanner.cs`.
- [X] T009 Implement the initial `LocalMalwareScanner` adapter in `ContosoDashboard/Services/LocalMalwareScanner.cs`, invoking configured `MpCmdRun.exe` with arguments `-Scan -ScanType 3 -File <path> -DisableRemediation`.
- [X] T010 Add shared document request/result DTOs and validation helpers in `ContosoDashboard/Services/DocumentContracts.cs`.
- [X] T011 Register options, storage, scanner, and document service dependencies in `ContosoDashboard/Program.cs`.

**Checkpoint**: Foundation ready - user story implementation can now begin.

---

## Phase 3: User Story 1 - Upload and Validate Documents (Priority: P1) MVP

**Goal**: Authenticate an employee, validate and store one or more files, scan them safely, and report per-file outcomes without exposing pending or rejected documents.

**Independent Test**: An authenticated employee uploads a valid supported file with required metadata and receives success; oversized, unsupported, mismatched, malware-positive, and missing-metadata uploads receive actionable errors; scanner outages remain pending and retry.

### Implementation for User Story 1

- [X] T012 [US1] Add `Document`, `DocumentTag`, `DocumentTask`, `DocumentShare`, and `DocumentActivity` entities with constraints from `data-model.md` (`Document.DocumentId`, `Document.Title`, `Document.Description`, `Document.Category`, `Document.OriginalFileName`, `Document.StorageKey`, `Document.ContentType`, `Document.DetectedContentType`, `Document.FileExtension`, `Document.SizeBytes`, `Document.UploadedByUserId`, `Document.UploadedAtUtc`, `Document.UpdatedAtUtc`, `Document.ProjectId`, `Document.ScanStatus`, `Document.ScanAttemptCount`, `Document.NextScanAttemptAtUtc`, `Document.LastScanError`, `DocumentTag.DocumentTagId`, `DocumentTag.DocumentId`, `DocumentTag.Tag`, `DocumentTask.DocumentId`, `DocumentTask.TaskId`, `DocumentShare.DocumentShareId`, `DocumentShare.DocumentId`, `DocumentShare.SharedByUserId`, `DocumentShare.RecipientUserId`, `DocumentShare.RecipientDepartment`, `DocumentShare.SharedAtUtc`, `DocumentActivity.DocumentActivityId`, `DocumentActivity.DocumentId`, `DocumentActivity.DocumentReferenceId`, `DocumentActivity.DocumentTitleSnapshot`, `DocumentActivity.ActorUserId`, `DocumentActivity.Action`, `DocumentActivity.OccurredAtUtc`, and `DocumentActivity.Details`) in `ContosoDashboard/Models/Document.cs`, `ContosoDashboard/Models/DocumentTag.cs`, `ContosoDashboard/Models/DocumentTask.cs`, `ContosoDashboard/Models/DocumentShare.cs`, and `ContosoDashboard/Models/DocumentActivity.cs`.
- [X] T013 [US1] Configure document DbSets, relationships, delete behavior, check/unique constraints, and indexes from `data-model.md` in `ContosoDashboard/Data/ApplicationDbContext.cs`.
- [X] T014 [US1] Add the initial document schema migration and migration instructions in `ContosoDashboard/Data/Migrations/` and `specs/001-document-upload-management/quickstart.md`.
- [X] T015 [US1] Implement MIME/signature allowlists, metadata validation, safe filename handling, and 25 MiB bounds in `ContosoDashboard/Services/DocumentValidationService.cs`.
- [X] T016 [US1] Implement upload authorization and the minimum document workflow in `ContosoDashboard/Services/DocumentService.cs`, including generated storage keys, transactional metadata persistence, rollback deletion, pending scan state, and authorization checks.
- [X] T017 [US1] Add the minimal durable retry worker for pending scans in `ContosoDashboard/Services/MalwareScanRetryWorker.cs`.
- [X] T018 [US1] Add authenticated multipart upload and document metadata endpoints in `ContosoDashboard/Endpoints/DocumentEndpoints.cs`, returning field errors, `202` for pending scans, and generic not-found responses where required.
- [X] T019 [US1] Add the upload page with per-file progress and outcomes, bounded `MemoryStream` copying, browser-file reference clearing, and `@key` reset in `ContosoDashboard/Pages/Documents.razor`.
- [X] T020 [US1] Add upload scope controls for personal, project, and task associations in `ContosoDashboard/Pages/Documents.razor`.
- [X] T021 [US1] Add document upload routes and authorization policies to `ContosoDashboard/Program.cs`.
- [X] T022 [US1] Update `ContosoDashboard/Shared/NavMenu.razor` to expose the documents page to authenticated users.
- [X] T023 [US1] Replace `EnsureCreated()` with migration startup behavior and document the clean training database reset in `ContosoDashboard/Program.cs` and `specs/001-document-upload-management/quickstart.md`.

**Checkpoint**: MVP complete - valid uploads are secure and independently testable; scanner outages remain pending and retry.

---

## Phase 4: Test Project (Post-MVP)

**Purpose**: Introduce deterministic test infrastructure after the MVP is complete.

- [ ] T024 Create `ContosoDashboard.Tests/ContosoDashboard.Tests.csproj` as an xUnit test project and reference `ContosoDashboard/ContosoDashboard.csproj`.
- [ ] T025 [P] Add xUnit, bUnit, EF Core SQLite, and ASP.NET Core test-host package references to `ContosoDashboard.Tests/ContosoDashboard.Tests.csproj`.
- [ ] T026 [P] Add `ContosoDashboard.Tests/ContosoDashboard.Tests.csproj` to `ContosoDashboard.sln`.
- [ ] T027 [P] Add shared test fixtures for authenticated users, SQLite databases, fake storage, and fake scanners in `ContosoDashboard.Tests/TestFixtures/`.

**Checkpoint**: Test infrastructure is ready; no application source changes are required for test setup.

---

## Phase 5: Retry Worker Hardening (Post-MVP)

**Purpose**: Harden durable scan recovery without changing the MVP's core behavior.

- [ ] T028 Add bounded exponential backoff and persisted next-attempt timestamps to `ContosoDashboard/Services/MalwareScanRetryWorker.cs`.
- [ ] T029 Add terminal scan-error handling that removes stored bytes and metadata while preserving a non-sensitive diagnostic in `ContosoDashboard/Services/MalwareScanRetryWorker.cs`.
- [ ] T030 Add startup recovery and duplicate-worker prevention to `ContosoDashboard/Services/MalwareScanRetryWorker.cs`.
- [ ] T031 Add scanner process timeout, cancellation, and executable-path validation to `ContosoDashboard/Services/LocalMalwareScanner.cs`.

**Checkpoint**: Retry recovery is durable, bounded, and safe across application restarts.

---

## Phase 6: User Story 2 - Find and Access Documents (Priority: P1)

**Goal**: Let authorized users find, inspect, preview, and download documents with stable pagination and generic inaccessible-document responses.

**Independent Test**: An authenticated employee lists, sorts, filters, searches, previews, and downloads only authorized documents; page size never exceeds 50 and denied access returns not-found.

### Implementation for User Story 2

- [ ] T032 [US2] Add authorized list, search, sort, filter, and stable 50-item pagination queries in `ContosoDashboard/Services/DocumentService.cs`.
- [ ] T033 [US2] Add authorized metadata, preview, and download operations with generic not-found responses and activity recording in `ContosoDashboard/Services/DocumentService.cs`.
- [ ] T034 [US2] Add list, metadata, preview, and download routes with secure stream headers in `ContosoDashboard/Endpoints/DocumentEndpoints.cs`.
- [ ] T035 [US2] Add the document list, filters, sorting, search, paging, and accessible actions in `ContosoDashboard/Pages/Documents.razor`.
- [ ] T036 [US2] Add document metadata and preview/download UI in `ContosoDashboard/Pages/DocumentDetails.razor`.
- [ ] T037 [US2] Add searchable document projection DTOs and stable ordering helpers in `ContosoDashboard/Services/DocumentContracts.cs`.
- [ ] T038 [US2] Add the `DocumentActivity` write helper for preview and download events in `ContosoDashboard/Services/DocumentService.cs`.

**Checkpoint**: User Story 2 is independently functional and excludes unauthorized documents.

---

## Phase 7: User Story 3 - Maintain and Share Documents (Priority: P2)

**Goal**: Enable authorized metadata edits, safe file replacement, atomic sharing, and permanent deletion with audit history.

**Independent Test**: An owner edits metadata, replaces a file, shares with eligible recipients, and deletes after confirmation; unauthorized mutations fail and mixed-recipient shares change nothing.

### Implementation for User Story 3

- [ ] T039 [US3] Add authorized metadata edit, file replacement, and deletion workflows with rollback and audit writes in `ContosoDashboard/Services/DocumentService.cs`.
- [ ] T040 [US3] Add atomic recipient validation and share creation/removal for users or departments in `ContosoDashboard/Services/DocumentService.cs`, enforcing `data-model.md` `DocumentShare.DocumentId`, `DocumentShare.SharedByUserId`, `DocumentShare.RecipientUserId`, `DocumentShare.RecipientDepartment`, and `DocumentShare.SharedAtUtc`.
- [ ] T041 [US3] Add edit, replacement, delete, share, and remove-share endpoints in `ContosoDashboard/Endpoints/DocumentEndpoints.cs`.
- [ ] T042 [US3] Add metadata editing, replacement, confirmation, and share controls to `ContosoDashboard/Pages/DocumentDetails.razor`.
- [ ] T043 [US3] Add the Shared with Me page with paginated authorized shares in `ContosoDashboard/Pages/SharedDocuments.razor`.
- [ ] T044 [US3] Add in-app notification creation for share recipients in `ContosoDashboard/Services/NotificationService.cs`.
- [ ] T045 [US3] Add `DocumentShare` and `DocumentActivity` delete behavior and audit snapshots to `ContosoDashboard/Data/ApplicationDbContext.cs`.

**Checkpoint**: User Story 3 is independently functional with atomic sharing and safe deletion.

---

## Phase 8: User Story 4 - Use Documents from Projects, Tasks, and the Dashboard (Priority: P2)

**Goal**: Connect documents to projects and tasks and surface current-user document counts and recent documents on familiar pages.

**Independent Test**: A project member attaches a document to a task, views project documents, sees the five latest authorized documents and document counts on the dashboard, and project/task deletion preserves the document.

### Implementation for User Story 4

- [ ] T046 [US4] Add project/task association and attachment operations that preserve documents when project or task records are deleted in `ContosoDashboard/Services/DocumentService.cs`.
- [ ] T047 [US4] Add project and task document list/attachment endpoints in `ContosoDashboard/Endpoints/DocumentEndpoints.cs`.
- [ ] T048 [US4] Add an authorized project document section to `ContosoDashboard/Pages/ProjectDetails.razor`.
- [ ] T049 [US4] Add `ContosoDashboard/Pages/TaskDetails.razor` for task metadata and document attachment/upload.
- [ ] T050 [US4] Change task detail navigation in `ContosoDashboard/Pages/Tasks.razor` to open `/tasks/{taskId}`.
- [ ] T051 [US4] Add current-user document count and five-item recent-document queries in `ContosoDashboard/Services/DashboardService.cs`.
- [ ] T052 [US4] Add document count and Recent Documents widgets to `ContosoDashboard/Pages/Index.razor`.
- [ ] T053 [US4] Add project-share and task-association notifications in `ContosoDashboard/Services/NotificationService.cs`.

**Checkpoint**: User Story 4 is independently functional and preserves documents across project/task deletion.

---

## Phase 9: User Story 5 - Review Document Activity (Priority: P3)

**Goal**: Give administrators an authorized audit log and aggregate usage reports.

**Independent Test**: An administrator views document activity and report summaries; a non-administrator receives a denied response.

### Implementation for User Story 5

- [ ] T054 [US5] Add administrator-only activity and reporting queries in `ContosoDashboard/Services/DocumentService.cs`.
- [ ] T055 [US5] Add administrator activity and report endpoints in `ContosoDashboard/Endpoints/DocumentEndpoints.cs`.
- [ ] T056 [US5] Add the administrator activity page in `ContosoDashboard/Pages/DocumentActivity.razor`.
- [ ] T057 [US5] Add the administrator reporting page in `ContosoDashboard/Pages/DocumentReports.razor`.
- [ ] T058 [US5] Add report DTOs for document types, active uploaders, and access patterns in `ContosoDashboard/Services/DocumentContracts.cs`.
- [ ] T059 [US5] Add administrator navigation entries in `ContosoDashboard/Shared/NavMenu.razor`.

**Checkpoint**: User Story 5 is independently functional and restricted to administrators.

---

## Phase 10: Non-US1 Tests (Post-MVP)

**Purpose**: Add deterministic regression coverage for all workflows introduced after the MVP.

- [ ] T060 [P] [US2] Add authorization, pagination, ordering, search, and generic 404 tests in `ContosoDashboard.Tests/Unit/DocumentServiceAuthorizationTests.cs`.
- [ ] T061 [P] [US2] Add preview/download contract tests and secure response-header assertions in `ContosoDashboard.Tests/Integration/DocumentTransferContractTests.cs`.
- [ ] T062 [P] [US2] Add document list, paging, and inaccessible-document component tests in `ContosoDashboard.Tests/Components/DocumentsComponentTests.cs`.
- [ ] T063 [P] [US3] Add metadata edit, replacement rollback, deletion, and audit tests in `ContosoDashboard.Tests/Integration/DocumentMaintenanceTests.cs`.
- [ ] T064 [P] [US3] Add atomic mixed-recipient share tests in `ContosoDashboard.Tests/Unit/DocumentShareTests.cs`.
- [ ] T065 [P] [US3] Add edit/share/delete authorization and accessible-control component tests in `ContosoDashboard.Tests/Components/DocumentDetailsComponentTests.cs`.
- [ ] T066 [P] [US4] Add project/task association and deletion-retention integration tests in `ContosoDashboard.Tests/Integration/DocumentAssociationTests.cs`.
- [ ] T067 [P] [US4] Add dashboard count/recent-document and task attachment component tests in `ContosoDashboard.Tests/Components/DocumentIntegrationComponentTests.cs`.
- [ ] T068 [P] [US5] Add administrator-only activity/report integration tests in `ContosoDashboard.Tests/Integration/DocumentReportingTests.cs`.
- [ ] T069 [P] [US5] Add denied non-administrator and report rendering component tests in `ContosoDashboard.Tests/Components/DocumentReportingComponentTests.cs`.
- [ ] T070 [P] Add retry worker backoff, restart recovery, duplicate prevention, and terminal-error tests in `ContosoDashboard.Tests/Integration/MalwareScanRetryWorkerTests.cs`.
- [ ] T071 [P] Add Windows Defender adapter tests that verify `MpCmdRun.exe` receives `-Scan -ScanType 3 -File <path> -DisableRemediation` in `ContosoDashboard.Tests/Unit/LocalMalwareScannerTests.cs`.

**Checkpoint**: Non-US1 behavior has deterministic unit, integration, contract, and component coverage.

---

## Phase 11: Polish & Cross-Cutting Concerns

**Purpose**: Complete documentation, accessibility, and repository-wide validation.

- [ ] T072 [P] Update `ContosoDashboard/Shared/NavMenu.razor` and `ContosoDashboard/wwwroot/css/site.css` for keyboard-visible focus, status announcements, and accessible document controls.
- [ ] T073 [P] Add operational scanner configuration and Windows Defender `MpCmdRun.exe` command details to `specs/001-document-upload-management/quickstart.md`.
- [ ] T074 [P] Document the migration/reset procedure and non-production mock authentication limitations in `specs/001-document-upload-management/quickstart.md`.
- [ ] T075 Run `dotnet restore` from the repository root.
- [ ] T076 Run `dotnet build ContosoDashboard.sln` from the repository root.
- [ ] T077 Run `dotnet test ContosoDashboard.sln` from the repository root.
- [ ] T078 Run `dotnet test ContosoDashboard.Tests/ContosoDashboard.Tests.csproj --filter "FullyQualifiedName~Document"` from the repository root.
- [ ] T079 Perform the manual LocalDB and Windows Defender scenarios in `specs/001-document-upload-management/quickstart.md`, recording any required manual-test evidence.

---

## Dependencies & Execution Order

### Phase Dependencies

- **Setup (Phase 1)**: No dependencies - can start immediately.
- **Foundational (Phase 2)**: Depends on Phase 1 completion - blocks all user stories.
- **User Story 1 (Phase 3)**: Depends on Phase 2 completion and is the MVP.
- **Test Project (Phase 4)**: Depends on MVP completion.
- **Retry Worker Hardening (Phase 5)**: Depends on Phase 4 and MVP completion.
- **User Stories 2-5 (Phases 6-9)**: Depend on the MVP; US2 and US3 may proceed independently after Phase 5, while US4 and US5 can proceed after their respective service contracts stabilize.
- **Non-US1 Tests (Phase 10)**: Depend on the test project and the corresponding user-story implementation.
- **Polish (Phase 11)**: Depends on all desired stories and tests being complete.

### User Story Dependencies

- **User Story 1 (P1)**: No dependency on other stories after the foundation.
- **User Story 2 (P1)**: Depends on US1 document persistence and access workflows.
- **User Story 3 (P2)**: Depends on US1 persistence and US2 authorization/read behavior.
- **User Story 4 (P2)**: Depends on US1 upload and US2 authorized listing.
- **User Story 5 (P3)**: Depends on activity writes from US1-US4.

### Within Each User Story

- Models and persistence configuration before service implementation.
- Validation and authorization before endpoints and UI.
- Service workflows before presentation integration.
- Story implementation before its post-MVP tests.
- Story complete before moving to the next priority where a single developer is assigned.

---

## Parallel Execution Examples

### User Story 1

```text
T012 Add document entities.
T015 Add validation service.
T017 Add initial retry worker.
```

T012, T015, and T017 touch different files and can run in parallel after the foundation.

### User Story 2

```text
T034 Add list/preview/download endpoints.
T035 Add document list UI.
T036 Add document details UI.
T037 Add query DTOs.
```

T034-T037 can proceed in parallel once the service contracts in T032-T033 are defined.

### User Story 3

```text
T041 Add maintenance endpoints.
T042 Add detail-page controls.
T043 Add Shared with Me page.
T044 Add share notifications.
```

T041-T044 touch different files and can proceed in parallel after T039-T040 establish the service behavior.

### User Story 4

```text
T048 Add project documents UI.
T049 Add task details UI.
T050 Update task navigation.
T052 Add dashboard widgets.
```

T048-T052 can proceed in parallel after T046-T047 establish the association APIs.

### User Story 5

```text
T056 Add activity page.
T057 Add reporting page.
T058 Add report DTOs.
T059 Add administrator navigation.
```

T056-T059 can proceed in parallel after T054-T055 establish the administrator queries and endpoints.

---

## Implementation Strategy

### MVP First (User Story 1 Only)

1. Complete Phase 1: Setup.
2. Complete Phase 2: Foundational.
3. Complete Phase 3: User Story 1.
4. **STOP and VALIDATE**: Run the US1 quickstart scenarios and `dotnet build ContosoDashboard.sln`.
5. Add the test project only after MVP validation.

### Incremental Delivery

1. Complete Setup + Foundational -> foundation ready.
2. Add US1 -> validate the MVP.
3. Add test infrastructure and harden retry behavior.
4. Add US2 -> validate independently.
5. Add US3 -> validate independently.
6. Add US4 -> validate independently.
7. Add US5 -> validate independently.
8. Add non-US1 tests and run all validation commands.

### Parallel Team Strategy

With multiple developers:

1. Team completes Setup + Foundational together.
2. One developer completes the MVP US1 and validates it.
3. After MVP validation, one developer adds test infrastructure and retry hardening.
4. Remaining developers implement US2-US5 in parallel, respecting the listed dependencies.
5. Test tasks are added after the corresponding story implementation and executed in the final validation phase.

---

## Notes

- [P] tasks = different files, no dependencies
- [Story] label maps task to specific user story for traceability
- Each user story should be independently completable and testable
- The MVP intentionally excludes the test project and retry hardening; both are added after MVP validation
- Windows Defender integration must use `MpCmdRun.exe` with `-Scan -ScanType 3 -File <path> -DisableRemediation`
- Stop at any checkpoint to validate the story independently
- Avoid vague tasks, same-file conflicts, and cross-story dependencies that break independence
