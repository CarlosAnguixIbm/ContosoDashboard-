using System.Security.Claims;
using ContosoDashboard.Data;
using ContosoDashboard.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace ContosoDashboard.Services;

public sealed class DocumentService
{
    private readonly ApplicationDbContext _dbContext;
    private readonly IFileStorageService _storage;
    private readonly IMalwareScanner _scanner;
    private readonly DocumentValidationService _validation;
    private readonly MalwareScanningOptions _scanOptions;

    public DocumentService(
        ApplicationDbContext dbContext,
        IFileStorageService storage,
        IMalwareScanner scanner,
        DocumentValidationService validation,
        IOptions<MalwareScanningOptions> scanOptions)
    {
        _dbContext = dbContext;
        _storage = storage;
        _scanner = scanner;
        _validation = validation;
        _scanOptions = scanOptions.Value;
    }

    public async Task<DocumentUploadResult> UploadAsync(
        ClaimsPrincipal user,
        DocumentUploadRequest request,
        CancellationToken cancellationToken)
    {
        var userId = GetUserId(user);
        var errors = new Dictionary<string, string[]>();

        if (string.IsNullOrWhiteSpace(request.Title) || request.Title.Length > 255)
        {
            errors["title"] = ["A title between 1 and 255 characters is required."];
        }

        if (!DocumentCategories.All.Contains(request.Category, StringComparer.Ordinal))
        {
            errors["category"] = ["Select a supported document category."];
        }

        if (request.Description?.Length > 2000)
        {
            errors["description"] = ["The description cannot exceed 2,000 characters."];
        }

        var validation = await _validation.ValidateAsync(
            request.Content,
            request.OriginalFileName,
            request.DeclaredContentType,
            request.SizeBytes,
            cancellationToken);
        foreach (var error in validation.Errors)
        {
            errors[error.Key] = error.Value;
        }

        if (!validation.IsValid || errors.Count > 0)
        {
            return new DocumentUploadResult(0, DocumentScanStatus.PendingScan, errors);
        }

        if (!await CanUploadToScopeAsync(userId, request.ProjectId, request.TaskId, cancellationToken))
        {
            return new DocumentUploadResult(
                0,
                DocumentScanStatus.PendingScan,
                new Dictionary<string, string[]> { ["scope"] = ["You are not authorized to upload to this scope."] });
        }

        string? storageKey = null;
        Document? document = null;
        try
        {
            request.Content.Position = 0;
            storageKey = await _storage.WriteAsync(request.Content, validation.Extension!, cancellationToken);
            var now = DateTime.UtcNow;
            document = new Document
            {
                Title = request.Title.Trim(),
                Description = request.Description?.Trim(),
                Category = request.Category,
                OriginalFileName = Path.GetFileName(request.OriginalFileName),
                StorageKey = storageKey,
                ContentType = request.DeclaredContentType.Split(';', StringSplitOptions.TrimEntries)[0],
                DetectedContentType = validation.DetectedContentType!,
                FileExtension = validation.Extension!.TrimStart('.'),
                SizeBytes = request.SizeBytes,
                UploadedByUserId = userId,
                UploadedAtUtc = now,
                UpdatedAtUtc = now,
                ProjectId = request.ProjectId,
                ScanStatus = DocumentScanStatus.PendingScan,
                ScanAttemptCount = 1,
                NextScanAttemptAtUtc = now.Add(_scanOptions.InitialRetryInterval)
            };

            foreach (var tag in request.Tags
                         .Where(tag => !string.IsNullOrWhiteSpace(tag))
                         .Select(tag => tag.Trim().ToLowerInvariant())
                         .Where(tag => tag.Length <= 100)
                         .Distinct())
            {
                document.Tags.Add(new DocumentTag { Tag = tag });
            }

            if (request.TaskId.HasValue)
            {
                document.DocumentTasks.Add(new DocumentTask { TaskId = request.TaskId.Value });
            }

            await using var transaction = await _dbContext.Database.BeginTransactionAsync(cancellationToken);
            _dbContext.Documents.Add(document);
            await _dbContext.SaveChangesAsync(cancellationToken);

            await using var storedContent = await _storage.ReadAsync(storageKey, cancellationToken);
            var scan = await _scanner.ScanAsync(storedContent, cancellationToken);
            if (scan.Outcome == MalwareScanOutcome.MalwareDetected)
            {
                _dbContext.Documents.Remove(document);
                await _dbContext.SaveChangesAsync(cancellationToken);
                await transaction.CommitAsync(cancellationToken);
                await _storage.DeleteAsync(storageKey, cancellationToken);
                return new DocumentUploadResult(
                    0,
                    DocumentScanStatus.PendingScan,
                    new Dictionary<string, string[]> { ["file"] = ["The file was rejected by the malware scan."] });
            }

            if (scan.Outcome == MalwareScanOutcome.Passed)
            {
                document.ScanStatus = DocumentScanStatus.Passed;
                document.NextScanAttemptAtUtc = null;
                document.LastScanError = null;
                _dbContext.DocumentActivities.Add(new DocumentActivity
                {
                    DocumentId = document.DocumentId,
                    DocumentReferenceId = document.DocumentId,
                    DocumentTitleSnapshot = document.Title,
                    ActorUserId = userId,
                    Action = DocumentActivityAction.Uploaded,
                    OccurredAtUtc = now
                });
            }
            else
            {
                document.LastScanError = scan.Error;
            }

            await _dbContext.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return new DocumentUploadResult(document.DocumentId, document.ScanStatus);
        }
        catch
        {
            if (document is not null && document.DocumentId > 0)
            {
                _dbContext.Entry(document).State = EntityState.Detached;
            }

            if (storageKey is not null)
            {
                await _storage.DeleteAsync(storageKey, CancellationToken.None);
            }

            throw;
        }
    }

    public async Task<IReadOnlyList<DocumentListItem>> GetMyDocumentsAsync(
        ClaimsPrincipal user,
        CancellationToken cancellationToken)
    {
        var userId = GetUserId(user);
        return await _dbContext.Documents
            .AsNoTracking()
            .Where(document => document.UploadedByUserId == userId && document.ScanStatus == DocumentScanStatus.Passed)
            .OrderByDescending(document => document.UploadedAtUtc)
            .ThenByDescending(document => document.DocumentId)
            .Select(document => new DocumentListItem(
                document.DocumentId,
                document.Title,
                document.Category,
                document.UploadedAtUtc,
                document.SizeBytes,
                document.Project == null ? null : document.Project.Name,
                document.ScanStatus))
            .ToListAsync(cancellationToken);
    }

    public async Task<DocumentListItem?> GetMetadataAsync(
        ClaimsPrincipal user,
        int documentId,
        CancellationToken cancellationToken)
    {
        var userId = GetUserId(user);
        return await _dbContext.Documents
            .AsNoTracking()
            .Where(document => document.DocumentId == documentId &&
                               document.UploadedByUserId == userId &&
                               document.ScanStatus == DocumentScanStatus.Passed)
            .Select(document => new DocumentListItem(
                document.DocumentId,
                document.Title,
                document.Category,
                document.UploadedAtUtc,
                document.SizeBytes,
                document.Project == null ? null : document.Project.Name,
                document.ScanStatus))
            .SingleOrDefaultAsync(cancellationToken);
    }

    private async Task<bool> CanUploadToScopeAsync(
        int userId,
        int? projectId,
        int? taskId,
        CancellationToken cancellationToken)
    {
        if (projectId is null && taskId is null)
        {
            return true;
        }

        var user = await _dbContext.Users.AsNoTracking().SingleAsync(
            currentUser => currentUser.UserId == userId,
            cancellationToken);

        if (projectId.HasValue)
        {
            var projectAllowed = await _dbContext.Projects.AsNoTracking().AnyAsync(
                project => project.ProjectId == projectId.Value &&
                           (project.ProjectManagerId == userId ||
                            project.ProjectMembers.Any(member => member.UserId == userId)),
                cancellationToken);
            if (!projectAllowed)
            {
                return false;
            }
        }

        if (taskId.HasValue)
        {
            var taskAllowed = await _dbContext.Tasks.AsNoTracking().AnyAsync(
                task => task.TaskId == taskId.Value &&
                        (task.AssignedUserId == userId ||
                         task.CreatedByUserId == userId ||
                         (task.ProjectId.HasValue &&
                          task.Project!.ProjectMembers.Any(member => member.UserId == userId))),
                cancellationToken);
            if (!taskAllowed)
            {
                return false;
            }
        }

        return user.Role != UserRole.Employee || projectId.HasValue || taskId.HasValue;
    }

    private static int GetUserId(ClaimsPrincipal user)
    {
        var value = user.FindFirstValue(ClaimTypes.NameIdentifier);
        return int.TryParse(value, out var userId) ? userId : throw new UnauthorizedAccessException();
    }
}
