namespace ContosoDashboard.Services;

public sealed class DocumentStorageOptions
{
    public const string SectionName = "DocumentStorage";
    public string RootPath { get; set; } = string.Empty;
}

public sealed class MalwareScanningOptions
{
    public const string SectionName = "MalwareScanning";
    public string ExecutablePath { get; set; } = string.Empty;
    public TimeSpan Timeout { get; set; } = TimeSpan.FromSeconds(30);
    public TimeSpan InitialRetryInterval { get; set; } = TimeSpan.FromMinutes(1);
    public TimeSpan MaximumRetryInterval { get; set; } = TimeSpan.FromMinutes(30);
}
