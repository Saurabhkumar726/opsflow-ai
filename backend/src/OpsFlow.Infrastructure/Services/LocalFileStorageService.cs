using Microsoft.Extensions.Configuration;
using OpsFlow.Application.Common.Interfaces;

namespace OpsFlow.Infrastructure.Services;

public sealed class LocalFileStorageService : IFileStorageService
{
    private readonly string _basePath;

    public LocalFileStorageService(IConfiguration configuration)
    {
        var configured = configuration["Storage:LocalPath"];
        _basePath = string.IsNullOrWhiteSpace(configured)
            ? Path.Combine(AppContext.BaseDirectory, "App_Data", "uploads")
            : Path.GetFullPath(configured);
    }

    public async Task<string> SaveAsync(
        Guid organizationId,
        string safeFileName,
        Stream content,
        CancellationToken cancellationToken = default)
    {
        var ext = Path.GetExtension(safeFileName);
        var fileId = $"{Guid.NewGuid():N}{ext}";
        var relativeKey = Path.Combine(organizationId.ToString("N"), fileId);
        var fullPath = Path.GetFullPath(Path.Combine(_basePath, relativeKey));

        if (!fullPath.StartsWith(_basePath, StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException("Invalid storage path.");
        }

        Directory.CreateDirectory(Path.GetDirectoryName(fullPath)!);

        await using var fs = new FileStream(fullPath, FileMode.CreateNew, FileAccess.Write, FileShare.None, 81920, useAsync: true);
        await content.CopyToAsync(fs, cancellationToken);

        return relativeKey.Replace('\\', '/');
    }

    public Task<Stream?> OpenReadAsync(string storageKey, CancellationToken cancellationToken = default)
    {
        var normalized = storageKey.Replace('/', Path.DirectorySeparatorChar);
        var fullPath = Path.GetFullPath(Path.Combine(_basePath, normalized));

        if (!fullPath.StartsWith(_basePath, StringComparison.OrdinalIgnoreCase) || !File.Exists(fullPath))
        {
            return Task.FromResult<Stream?>(null);
        }

        Stream stream = new FileStream(fullPath, FileMode.Open, FileAccess.Read, FileShare.Read, 81920, useAsync: true);
        return Task.FromResult<Stream?>(stream);
    }
}
