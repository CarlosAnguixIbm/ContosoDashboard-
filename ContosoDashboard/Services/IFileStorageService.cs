namespace ContosoDashboard.Services;

public interface IFileStorageService
{
    Task<string> WriteAsync(Stream content, string extension, CancellationToken cancellationToken);
    Task<Stream> ReadAsync(string storageKey, CancellationToken cancellationToken);
    Task DeleteAsync(string storageKey, CancellationToken cancellationToken);
    Task<bool> ExistsAsync(string storageKey, CancellationToken cancellationToken);
}
