
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using TrackUp.Api_.Infrastructure.Presence;

namespace TrackUp.Api_.Presentation.Hubs;

[Authorize]
public sealed class ChatHub(PresenceTracker presenceTracker) : Hub
{
    public override async Task OnConnectedAsync()
    {
        var userId = Context.UserIdentifier!;
        var connectionId = Context.ConnectionId;

        var isOnline = presenceTracker.AddConnection(userId, connectionId);

        if (isOnline)
        {
            await Clients.All.SendAsync("UserStatusChanged", new
            {
                UserId = userId,
                IsOnline = true
            });
        }

        await base.OnConnectedAsync();
    }

    public override async Task OnDisconnectedAsync(Exception? exception)
    {
        var userId = Context.UserIdentifier!;
        var connectionId = Context.ConnectionId;

        var isOffline = presenceTracker.RemoveConnection(userId, connectionId);

        if (isOffline)
        {
            await Clients.All.SendAsync("UserStatusChanged", new
            {
                UserId = userId,
                IsOnline = false
            });
        }

        await base.OnDisconnectedAsync(exception);
    }
}
