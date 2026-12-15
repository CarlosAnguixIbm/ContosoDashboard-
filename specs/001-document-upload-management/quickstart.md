# Quickstart: Validate Document Upload and Management

## Prerequisites

- The SDK matching the `TargetFramework` in `ContosoDashboard/ContosoDashboard.csproj` (`net11.0`)
- SQL Server LocalDB
- A local malware scanner executable or service configured for the application
- A writable local directory outside `wwwroot` for document storage
- A browser with JavaScript enabled

## Configuration

1. Configure `ConnectionStrings:DefaultConnection` for LocalDB.
2. Configure `DocumentStorage:RootPath` to a directory outside `wwwroot`.
3. Configure `MalwareScanning:ExecutablePath`, `Timeout`, and retry settings. Do not configure a remote/cloud scanner for the offline workflow.
   The default configuration uses `C:\Program Files\Windows Defender\MpCmdRun.exe`.
4. Run the application from the repository root:

   ```powershell
   dotnet run --project ContosoDashboard/ContosoDashboard.csproj
   ```

5. Open the HTTPS URL printed by `dotnet run` and sign in with one of the seeded mock users.

The mock authentication is for training only and must not be described as production identity.

## Automated validation

Run from the repository root:

```powershell
dotnet restore
dotnet build ContosoDashboard.sln
dotnet test ContosoDashboard.sln
dotnet test ContosoDashboard.Tests/ContosoDashboard.Tests.csproj --filter "FullyQualifiedName~Document"
```

Expected outcome:

- Build succeeds without warnings promoted by the repository's build configuration.
- Unit, integration, component, and contract tests pass.
- Upload rollback, scan retry, authorization, pagination, deletion, sharing, and reporting tests are included.

## Migration and clean training database reset

The application uses EF Core migrations for document schema changes. On a clean
training workstation, run:

```powershell
dotnet tool restore
dotnet ef database update --project ContosoDashboard/ContosoDashboard.csproj
```

The application also applies pending migrations at startup. The previous
`EnsureCreated()` behavior cannot add document tables to an existing database.
For a disposable training database, stop the application and reset it with:

```powershell
dotnet ef database drop --project ContosoDashboard/ContosoDashboard.csproj --force
dotnet ef database update --project ContosoDashboard/ContosoDashboard.csproj
```

The reset removes all training data and is not suitable for production data.

## Manual scenarios

### 1. Upload and validate

1. Sign in as `Ni Kang`.
2. Open **Documents** and select a valid PDF smaller than 25 MiB.
3. Enter a title and category, then submit.
4. Observe per-file progress and a success or pending-scan result.

Expected:

- The document appears only after scanning succeeds.
- Metadata shows title, category, upload time, size, type, and project if selected.
- A renamed executable, mismatched MIME type, unsupported type, or file over 25 MiB is rejected with a field-level actionable error.
- No document record or visible result remains after a post-storage failure.

### 2. Find, preview, and download

1. Upload or locate a PDF and a PNG.
2. Filter by category and project, sort by upload date, and search by title, tag, uploader, or project.
3. Preview the PDF/PNG and download one document.

Expected:

- Search and list results contain only authorized documents.
- Stable pages contain no more than 50 items.
- Preview opens in-browser; download uses the original display name as an attachment name.
- Download/preview activity is recorded.

### 3. Authorization and sharing

1. Sign in as `Ni Kang`, upload a document, and share it with `Floris Kregel`.
2. Sign in as `Floris Kregel` and open **Shared with Me**.
3. Attempt to edit or delete the document as an unauthorized user.

Expected:

- The recipient sees the document and receives an in-app notification.
- Unauthorized edit/delete actions are denied.
- A share request containing an invalid recipient changes no existing shares and identifies the invalid recipient.
- A deleted document or removed permission produces the same generic not-found response as a nonexistent document.

### 4. Project/task integration

1. Open a project to which the current user belongs.
2. Upload a project document and attach a document from a task detail view.
3. Delete the associated project or task.

Expected:

- Project/team users see authorized project documents.
- Task attachment associates the document with the task and project.
- Deleting the project/task removes only that association; the document remains available to its owner and explicit recipients.

### 5. Scanner outage and retry

1. Stop the configured local scanner.
2. Upload a valid document.
3. Restart the scanner and wait for the retry worker.

Expected:

- The upload remains in `PendingScan` and is not accessible.
- The retry worker resumes after restart and makes the document available after a successful scan.
- A definitive malware match rejects and removes the upload.

### 6. Administrator audit and reporting

1. Sign in as `System Administrator`.
2. Open **Document Activity** and **Document Reports**.
3. Sign in as a non-administrator and attempt to open both routes.

Expected:

- Administrator activity includes upload, preview/download, edit/replacement, delete, and share events with actor and time.
- Reports show most-uploaded types, active uploaders, and access patterns for the selected range.
- Non-administrators receive a denied response.

## Cleanup

For a clean training reset, stop the application and recreate the LocalDB database using the repository's documented reset command. Re-run migrations and seed data before repeating upload tests.
