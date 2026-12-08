using Microsoft.AspNetCore.SignalR;
using OpsFlow.API.Hubs;
using OpsFlow.Application.Common.Interfaces;
using OpsFlow.Application.Features.Notifications.Interfaces;
using OpsFlow.Domain.Entities;

namespace OpsFlow.API.Services;

public sealed class SignalRNotificationService : INotificationService
{
    private readonly IApplicationDbContext _db;
    private readonly IHubContext<NotificationsHub> _hub;

    public SignalRNotificationService(IApplicationDbContext db, IHubContext<NotificationsHub> hub)
    {
        _db = db;
        _hub = hub;
    }

    public async Task NotifyUserAsync(
        Guid organizationId,
        Guid userId,
        string title,
        string message,
        string type,
        string? entityType = null,
        string? entityId = null,
        CancellationToken cancellationToken = default)
    {
        var notification = new Notification
        {
            OrganizationId = organizationId,
            UserId = userId,
            Title = title,
            Message = message,
            Type = type,
            EntityType = entityType,
            EntityId = entityId,
            IsRead = false
        };

        _db.Notifications.Add(notification);
        await _db.SaveChangesAsync(cancellationToken);

        await _hub.Clients.Group($"user:{userId}").SendAsync("ReceiveNotification", new
        {
            notification.Id,
            notification.Title,
            notification.Message,
            notification.Type,
            notification.EntityType,
            notification.EntityId,
            notification.IsRead,
            notification.CreatedAt
        }, cancellationToken);
    }
}
