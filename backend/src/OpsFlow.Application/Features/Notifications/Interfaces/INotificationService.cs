namespace OpsFlow.Application.Features.Notifications.Interfaces;

public interface INotificationService
{
    Task NotifyUserAsync(
        Guid organizationId,
        Guid userId,
        string title,
        string message,
        string type,
        string? entityType = null,
        string? entityId = null,
        CancellationToken cancellationToken = default);
}
