# Phase 0: Research

## Decision: Local filesystem storage behind a replaceable interface

**Rationale:** The feature must operate offline and preserve a future cloud migration path. A local adapter can use generated relative keys and keep the storage implementation independent from document workflows.

**Alternatives considered:**
- Store bytes in SQL Server: rejected because the constitution requires local file storage for this training feature and database bloat would reduce maintainability.
- Use a cloud SDK directly: rejected because core workflows must work offline and no cloud dependency is allowed.
- Use user-supplied filenames as paths: rejected because of traversal, collision, and overwrite risks.

## Decision: Durable pending scan state with a hosted retry worker

**Rationale:** A scan timeout or outage must not make a document available and must recover automatically. Persisting `PendingScan` plus `NextRetryAt` allows retries to survive application restarts. A hosted worker polls only pending records and uses bounded backoff.

**Alternatives considered:**
- Reject immediately on scanner outage: rejected because the clarified behavior requires automatic retry.
- Retry only in the request: rejected because it would tie recovery to an active browser request and lose retry state after restart.
- Mark a transient outage as available: rejected because it violates the malware gate.

## Decision: Local scanner adapter invokes a configured local executable/service

**Rationale:** The feature needs a real malware boundary without introducing cloud dependencies. The adapter is configurable and throws a typed transient exception for unavailable or timed-out scans. A scanner match is a terminal rejection. Tests substitute a fake scanner.

**Alternatives considered:**
- Embed an antivirus engine: rejected because it would introduce a large unmanaged dependency and is not present in the repository.
- Implement filename-only validation: rejected because it does not satisfy malware scanning.
- Allow uploads with no scanner configured: rejected because it would make a security control optional.

## Decision: Validate MIME type and content signatures before storage

**Rationale:** Accepted types are known and finite. Validate the browser declaration and file signature against the same allowlist before creating any file or database record. The signature check prevents a renamed executable or mismatched Office file from entering storage.

**Alternatives considered:**
- Trust the browser MIME type: rejected because it is client-controlled.
- Use extension-only validation: rejected because it does not detect renamed or mismatched content.
- Fully parse every Office document: rejected as unnecessary for the specified signature gate; signature validation plus scanner coverage is sufficient.

## Decision: Use EF Core entities with integer keys and text categories

**Rationale:** This matches existing application conventions and the stakeholder constraints. Normalized tags and a task join entity support searching and associations without encoding complex data in JSON columns. Nullable project/task foreign keys preserve documents when those objects are deleted.

**Alternatives considered:**
- GUID document keys: rejected by the stakeholder requirement for integer keys.
- Integer category enum: rejected by the stakeholder requirement to store text categories.
- JSON tag list: rejected because it complicates indexed search and referential validation.
- Hard-delete project/task associations through cascade delete: rejected because documents must remain available.

## Decision: Explicit share recipients for users or departments

**Rationale:** The existing repository has users and department claims but no separate team entity. A share can therefore target one user or a department, preserving the requirement to share with selected users or teams without inventing a new team model. Eligibility is checked before the transaction and the entire share operation is atomic.

**Alternatives considered:**
- Share only to users: rejected because the specification explicitly includes teams.
- Introduce a new Team entity: rejected as speculative because the existing department field already supplies the team boundary.
- Share to project membership only: rejected because explicit shares can target users outside a project.

## Decision: Authorized minimal API endpoints for file transfer and document operations

**Rationale:** Blazor Server components are suitable for metadata UI, but authenticated HTTP endpoints provide deterministic response codes and streaming behavior for upload, preview, and download. The endpoints remain thin and delegate all authorization and workflow logic to `DocumentService`.

**Alternatives considered:**
- Serve files through static files: rejected because it bypasses authorization.
- Use Blazor component streams only: rejected because preview/download responses and cache/content headers are harder to enforce consistently.
- Add a separate backend project: rejected because it would violate the current single-project architecture and add avoidable complexity.

## Decision: Stable pagination with an explicit maximum page size

**Rationale:** Every list and search query uses deterministic ordering (`UploadDateUtc DESC`, `DocumentId DESC`) and clamps page size to 50. This provides stable pages and bounded query/result costs.

**Alternatives considered:**
- Offset pagination without a tie-breaker: rejected because results can move between pages.
- Cursor pagination: rejected as unnecessary for the expected training volume and UI behavior.
- Allow arbitrary page sizes: rejected because the specification sets a maximum of 50.

## Decision: Preserve audit records after document deletion

**Rationale:** Audit records must remain available to administrators after a document is deleted. Store a required document reference snapshot and nullable document foreign key. Deleting the document sets the foreign key to null while preserving actor, action, time, and title.

**Alternatives considered:**
- Cascade-delete activity: rejected because it destroys required audit history.
- Prevent document deletion while activity exists: rejected because it conflicts with permanent deletion.
- Store all document details in the activity row: rejected as redundant; only the stable reference and title snapshot are needed.

## Decision: Introduce an EF migration strategy with a documented clean-database reset

**Rationale:** The existing application uses `EnsureCreated()` and has no migration history. Adding tables to an existing database requires a migration process or a reset. The implementation should add migrations and a documented training reset, while not claiming to migrate arbitrary existing production data.

**Alternatives considered:**
- Continue using `EnsureCreated()` only: rejected because it does not update existing schemas.
- Add SQL scripts to the application: rejected as less maintainable than EF migrations.
- Automatically drop existing data: rejected because it is destructive and violates preservation expectations.

## Remaining implementation questions

No unresolved specification questions remain for planning. Configuration details such as the exact local scanner executable path, timeout duration, and retry intervals are deployment settings and will be captured in `appsettings` and quickstart documentation during implementation.
