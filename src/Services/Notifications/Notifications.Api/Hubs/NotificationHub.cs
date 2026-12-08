using System;
using System.Security.Claims;
using System.Threading.Tasks;
using GymPlatform.Common.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.Logging;

namespace Notifications.Api.Hubs;

[Authorize]
// Defines the SignalR hub that manages live WebSocket connections for notifications.
public sealed class NotificationHub : Hub
{
    private readonly ILogger<NotificationHub> _logger;

    public NotificationHub(ILogger<NotificationHub> logger)
    {
        _logger = logger;
    }

    // Builds the unique room name for a single user
    public static string GetUserGroup(Guid userId) => $"user:{userId:D}";

    // Builds the shared room name for a specific role inside a gym
    public static string GetGymRoleGroup(Guid gymId, string role) => $"gym:{gymId:D}:role:{role}";

    // Runs automatically every time a browser opens a live SignalR connection to this hub.
    public override async Task OnConnectedAsync()
    {
        var userId = Context.User.GetUserId();
        if (userId != Guid.Empty)
        {
            await Groups.AddToGroupAsync(Context.ConnectionId, GetUserGroup(userId));
        }

        var role = Context.User?.FindFirst(ClaimTypes.Role)?.Value
                   ?? Context.User?.FindFirst("role")?.Value;

        Guid? joinedGymId = null;
        if (Context.User.TryGetGymId(out var gymId) && !string.IsNullOrWhiteSpace(role))
        {
            await Groups.AddToGroupAsync(Context.ConnectionId, GetGymRoleGroup(gymId, role));
            joinedGymId = gymId;
        }

        _logger.LogInformation(
            "SignalR connection established: ConnectionId={ConnectionId}, UserId={UserId}, GymId={GymId}, Role={Role}",
            Context.ConnectionId,
            userId != Guid.Empty ? userId : null,
            joinedGymId,
            role ?? "none");

        await base.OnConnectedAsync();
    }

    // Runs automatically when a browser closes the SignalR connection or loses network.
    public override async Task OnDisconnectedAsync(Exception? exception)
    {
        var userId = Context.User.GetUserId();

        if (exception is not null)
        {
            _logger.LogWarning(
                exception,
                "SignalR connection disconnected with error: ConnectionId={ConnectionId}, UserId={UserId}",
                Context.ConnectionId,
                userId != Guid.Empty ? userId : null);
        }
        else
        {
            _logger.LogInformation(
                "SignalR connection closed: ConnectionId={ConnectionId}, UserId={UserId}",
                Context.ConnectionId,
                userId != Guid.Empty ? userId : null);
        }

        await base.OnDisconnectedAsync(exception);
    }
}
