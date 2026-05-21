using Microsoft.AspNetCore.SignalR;

namespace Skillforge.Hubs;

/// <summary>
/// SignalR hub that enables real-time push notifications.
/// Clients join a user-specific group so the server can target
/// individual users when their data changes.
/// </summary>
public class SkillforgeHub : Hub
{
    /// <summary>
    /// Called by the client after connecting to join their personal group.
    /// </summary>
    public Task JoinUserGroup(string userId)
        => Groups.AddToGroupAsync(Context.ConnectionId, $"user_{userId}");

    /// <summary>
    /// Called by the client after connecting to join their role-level broadcast group.
    /// Enables the server to push data-change events to all users of a given role.
    /// </summary>
    public Task JoinRoleGroup(string role)
        => Groups.AddToGroupAsync(Context.ConnectionId, $"role_{role}");
}
