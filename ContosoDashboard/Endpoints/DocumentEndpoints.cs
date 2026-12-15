using System.Security.Claims;
using ContosoDashboard.Services;
using Microsoft.AspNetCore.Mvc;

namespace ContosoDashboard.Endpoints;

public static class DocumentEndpoints
{
    public static IEndpointRouteBuilder MapDocumentEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/api/documents").RequireAuthorization("Employee");

        group.MapPost("/", async (
            HttpContext httpContext,
            DocumentService documentService,
            CancellationToken cancellationToken) =>
        {
            if (!httpContext.Request.HasFormContentType)
            {
                return Results.BadRequest(new { error = "A multipart form request is required." });
            }

            var form = await httpContext.Request.ReadFormAsync(cancellationToken);
            var file = form.Files.GetFile("file");
            if (file is null)
            {
                return Results.BadRequest(new { error = "A file is required." });
            }

            if (file.Length > DocumentValidationService.MaximumFileSizeBytes)
            {
                return Results.Json(
                    new { errors = new Dictionary<string, string[]> { ["file"] = ["The file exceeds the 25 MiB limit."] } },
                    statusCode: StatusCodes.Status413PayloadTooLarge);
            }

            await using var content = new MemoryStream((int)file.Length);
            await file.CopyToAsync(content, cancellationToken);
            content.Position = 0;

            var request = new DocumentUploadRequest
            {
                Title = form["title"].ToString(),
                Description = NullIfWhiteSpace(form["description"]),
                Category = form["category"].ToString(),
                ProjectId = ParseNullableInt(form["projectId"]),
                TaskId = ParseNullableInt(form["taskId"]),
                Tags = form["tags"].Where(tag => tag is not null).Cast<string>().ToArray(),
                Content = content,
                OriginalFileName = file.FileName,
                DeclaredContentType = file.ContentType,
                SizeBytes = file.Length
            };

            var result = await documentService.UploadAsync(httpContext.User, request, cancellationToken);
            if (result.Errors is not null)
            {
                return Results.BadRequest(new { errors = result.Errors });
            }

            return Results.Accepted($"/api/documents/{result.DocumentId}", new
            {
                documentId = result.DocumentId,
                scanStatus = result.ScanStatus.ToString()
            });
        }).DisableAntiforgery();

        group.MapGet("/", async (
            HttpContext httpContext,
            DocumentService documentService,
            CancellationToken cancellationToken) =>
            Results.Ok(await documentService.GetMyDocumentsAsync(httpContext.User, cancellationToken)));

        group.MapGet("/{documentId:int}", async (
            int documentId,
            HttpContext httpContext,
            DocumentService documentService,
            CancellationToken cancellationToken) =>
        {
            var document = await documentService.GetMetadataAsync(httpContext.User, documentId, cancellationToken);
            return document is null ? Results.NotFound() : Results.Ok(document);
        });

        return endpoints;
    }

    private static int? ParseNullableInt(string? value) =>
        int.TryParse(value, out var parsed) ? parsed : null;

    private static string? NullIfWhiteSpace(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value;
}
