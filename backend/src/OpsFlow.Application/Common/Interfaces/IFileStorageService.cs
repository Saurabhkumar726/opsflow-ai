namespace OpsFlow.Application.Common.Interfaces;

public interface IFileStorageService
{
    Task<string> SaveAsync(
        Guid organizationId,
        string safeFileName,
        Stream content,
        CancellationToken cancellationToken = default);

    Task<Stream?> OpenReadAsync(
        string storageKey,
        CancellationToken cancellationToken = default);
}
