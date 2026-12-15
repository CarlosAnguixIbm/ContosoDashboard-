using System.IO.Compression;
using System.Text;

namespace ContosoDashboard.Services;

public sealed class DocumentValidationService
{
    public const long MaximumFileSizeBytes = 25 * 1024 * 1024;

    private static readonly Dictionary<string, (string MimeType, string Extension)> AllowedTypes =
        new(StringComparer.OrdinalIgnoreCase)
        {
            ["application/pdf"] = ("application/pdf", ".pdf"),
            ["application/msword"] = ("application/msword", ".doc"),
            ["application/vnd.openxmlformats-officedocument.wordprocessingml.document"] = ("application/vnd.openxmlformats-officedocument.wordprocessingml.document", ".docx"),
            ["application/vnd.ms-excel"] = ("application/vnd.ms-excel", ".xls"),
            ["application/vnd.openxmlformats-officedocument.spreadsheetml.sheet"] = ("application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", ".xlsx"),
            ["application/vnd.ms-powerpoint"] = ("application/vnd.ms-powerpoint", ".ppt"),
            ["application/vnd.openxmlformats-officedocument.presentationml.presentation"] = ("application/vnd.openxmlformats-officedocument.presentationml.presentation", ".pptx"),
            ["text/plain"] = ("text/plain", ".txt"),
            ["image/jpeg"] = ("image/jpeg", ".jpg"),
            ["image/png"] = ("image/png", ".png")
        };

    public async Task<DocumentValidationResult> ValidateAsync(
        Stream content,
        string originalFileName,
        string declaredContentType,
        long sizeBytes,
        CancellationToken cancellationToken)
    {
        var errors = new Dictionary<string, string[]>();
        if (sizeBytes <= 0)
        {
            errors["file"] = ["The file is empty."];
        }
        else if (sizeBytes > MaximumFileSizeBytes)
        {
            errors["file"] = ["The file exceeds the 25 MiB limit."];
        }

        if (string.IsNullOrWhiteSpace(originalFileName))
        {
            errors["file"] = ["A file name is required."];
        }

        var normalizedDeclaredType = declaredContentType.Split(';', StringSplitOptions.TrimEntries)[0];
        if (!AllowedTypes.TryGetValue(normalizedDeclaredType, out var allowedType))
        {
            errors["file"] = ["The file type is not supported."];
            return new DocumentValidationResult(false, null, null, errors);
        }

        if (!content.CanSeek)
        {
            errors["file"] = ["The uploaded file stream cannot be validated."];
            return new DocumentValidationResult(false, null, null, errors);
        }

        var originalPosition = content.Position;
        try
        {
            content.Position = 0;
            var detectedType = await DetectContentTypeAsync(content, cancellationToken);
            if (detectedType is null || !AllowedTypes.TryGetValue(detectedType, out var detected) ||
                !string.Equals(detected.MimeType, allowedType.MimeType, StringComparison.OrdinalIgnoreCase))
            {
                errors["file"] = ["The declared file type does not match the file contents."];
                return new DocumentValidationResult(false, null, null, errors);
            }

            return new DocumentValidationResult(true, detected.MimeType, detected.Extension, errors);
        }
        finally
        {
            content.Position = originalPosition;
        }
    }

    private static async Task<string?> DetectContentTypeAsync(Stream content, CancellationToken cancellationToken)
    {
        var header = new byte[8];
        var bytesRead = await content.ReadAsync(header.AsMemory(0, header.Length), cancellationToken);
        if (bytesRead >= 4 && header[..4].SequenceEqual("%PDF"u8.ToArray()))
        {
            return "application/pdf";
        }

        if (bytesRead >= 8 && header.SequenceEqual(new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A }))
        {
            return "image/png";
        }

        if (bytesRead >= 3 && header[..3].SequenceEqual(new byte[] { 0xFF, 0xD8, 0xFF }))
        {
            return "image/jpeg";
        }

        if (bytesRead >= 8 &&
            header[..8].SequenceEqual(new byte[] { 0xD0, 0xCF, 0x11, 0xE0, 0xA1, 0xB1, 0x1A, 0xE1 }))
        {
            content.Position = 0;
            return await DetectOleTypeAsync(content, cancellationToken);
        }

        if (bytesRead >= 4 && header[..4].SequenceEqual(new byte[] { 0x50, 0x4B, 0x03, 0x04 }))
        {
            content.Position = 0;
            return DetectOpenXmlType(content);
        }

        content.Position = 0;
        var probe = new byte[Math.Min(4096, content.Length)];
        var probeLength = await content.ReadAsync(probe.AsMemory(0, probe.Length), cancellationToken);
        return IsLikelyText(probe.AsSpan(0, probeLength)) ? "text/plain" : null;
    }

    private static async Task<string?> DetectOleTypeAsync(Stream content, CancellationToken cancellationToken)
    {
        var buffer = new byte[Math.Min(1024 * 1024, content.Length)];
        var read = await content.ReadAsync(buffer.AsMemory(0, buffer.Length), cancellationToken);
        var text = Encoding.Latin1.GetString(buffer, 0, read);
        if (text.Contains("WordDocument", StringComparison.Ordinal))
        {
            return "application/msword";
        }

        if (text.Contains("Workbook", StringComparison.Ordinal))
        {
            return "application/vnd.ms-excel";
        }

        if (text.Contains("PowerPoint Document", StringComparison.Ordinal))
        {
            return "application/vnd.ms-powerpoint";
        }

        return null;
    }

    private static string? DetectOpenXmlType(Stream content)
    {
        try
        {
            using var archive = new ZipArchive(content, ZipArchiveMode.Read, leaveOpen: true);
            var entries = archive.Entries.Select(entry => entry.FullName).ToHashSet(StringComparer.OrdinalIgnoreCase);
            if (entries.Contains("word/document.xml"))
            {
                return "application/vnd.openxmlformats-officedocument.wordprocessingml.document";
            }

            if (entries.Contains("xl/workbook.xml"))
            {
                return "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";
            }

            if (entries.Contains("ppt/presentation.xml"))
            {
                return "application/vnd.openxmlformats-officedocument.presentationml.presentation";
            }
        }
        catch (InvalidDataException)
        {
            return null;
        }

        return null;
    }

    private static bool IsLikelyText(ReadOnlySpan<byte> bytes)
    {
        foreach (var value in bytes)
        {
            if (value is < 0x20 and not ((byte)'\r') and not ((byte)'\n') and not ((byte)'\t'))
            {
                return false;
            }
        }

        return true;
    }
}
