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
    // Logger instance for tracking SignalR connection lifecycle events.
    private readonly ILogger<NotificationHub> _logger;

    // Receives the logger from ASP.NET Core dependency injection.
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
        // Reads the logged-in user's ID from their JWT token.
        var userId = Context.User.GetUserId();
        // Checks that a valid user ID was found in the token.
        if (userId != Guid.Empty)
        {
            // Puts this browser tab's connection into that user's personal notification room.
            await Groups.AddToGroupAsync(Context.ConnectionId, GetUserGroup(userId));
        }

        // Reads the user's role (e.g. "2" for Gym Owner, "3" for Receptionist) from the token.
        var role = Context.User?.FindFirst(ClaimTypes.Role)?.Value
                   ?? Context.User?.FindFirst("role")?.Value;

        // Checks that the token has both a valid gym ID and a role.
        Guid? joinedGymId = null;
        if (Context.User.TryGetGymId(out var gymId) && !string.IsNullOrWhiteSpace(role))
        {
            // Puts this browser tab's connection into that gym-and-role room.
            await Groups.AddToGroupAsync(Context.ConnectionId, GetGymRoleGroup(gymId, role));
            joinedGymId = gymId;
        }

        // Logs that the SignalR connection was established and which groups it joined.
        _logger.LogInformation(
            "SignalR connection established: ConnectionId={ConnectionId}, UserId={UserId}, GymId={GymId}, Role={Role}",
            Context.ConnectionId,
            userId != Guid.Empty ? userId : null,
            joinedGymId,
            role ?? "none");

        // Lets SignalR finish its default connection setup.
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
