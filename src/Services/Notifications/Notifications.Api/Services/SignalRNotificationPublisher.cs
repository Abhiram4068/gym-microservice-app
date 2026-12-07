using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.Logging;
using Notifications.Api.Hubs;
using Notifications.Application.DTOs;
using Notifications.Application.Interfaces;

namespace Notifications.Api.Services;

public sealed class SignalRNotificationPublisher : IRealtimeNotificationPublisher
{
    public const string ClientMethodName = "ReceiveNotification";

    private readonly IHubContext<NotificationHub> _hubContext;
    private readonly ILogger<SignalRNotificationPublisher> _logger;

    public SignalRNotificationPublisher(
        IHubContext<NotificationHub> hubContext,
        ILogger<SignalRNotificationPublisher> logger)
    {
        _hubContext = hubContext;
        _logger = logger;
    }

    public async Task PublishToGymRoleAsync(
        Guid gymId,
        string role,
        InAppNotificationDto notification,
        CancellationToken cancellationToken = default)
    {
        var groupName = NotificationHub.GetGymRoleGroup(gymId, role);

        await _hubContext.Clients
            .Group(groupName)
            .SendAsync(ClientMethodName, notification, cancellationToken);

        _logger.LogInformation(
            "SignalR notification sent: NotificationId={NotificationId}, Type={Type}, Group={GroupName}, Event={EventName}",
            notification.Id,
            notification.Type,
            groupName,
            ClientMethodName);
    }

    public async Task PublishToUserAsync(
        Guid userId,
        InAppNotificationDto notification,
        CancellationToken cancellationToken = default)
    {
        var groupName = NotificationHub.GetUserGroup(userId);

        await _hubContext.Clients
            .Group(groupName)
            .SendAsync(ClientMethodName, notification, cancellationToken);

        _logger.LogInformation(
            "SignalR notification sent: NotificationId={NotificationId}, Type={Type}, Group={GroupName}, Event={EventName}",
            notification.Id,
            notification.Type,
            groupName,
            ClientMethodName);
    }
}
