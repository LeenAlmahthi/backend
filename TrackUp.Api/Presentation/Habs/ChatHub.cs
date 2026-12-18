using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using TrackUp.Api_.Domain.Model.Connections;
using TrackUp.Api_.Infrastructure.Data;
using TrackUp.Api_.Infrastructure.Presence;

namespace TrackUp.Api_.Presentation.Hubs;

[Authorize]
public sealed class ChatHub(PresenceTracker tracker, TrackUpDataContext db) : Hub
{
    public override async Task OnConnectedAsync()
    {
        if (Context.UserIdentifier is string id && tracker.AddConnection(id, Context.ConnectionId))
            await NotifyPeersAsync(id);
        await base.OnConnectedAsync();
    }

    public override async Task OnDisconnectedAsync(Exception? exception)
    {
        if (Context.UserIdentifier is string id && tracker.RemoveConnection(id, Context.ConnectionId))
            await NotifyPeersAsync(id);
        await base.OnDisconnectedAsync(exception);
    }

    private async Task NotifyPeersAsync(string id)
    {
        var peers = await db.Connections.AsNoTracking()
            .Where(c => c.Status == ConnectionStatuses.Accepted && (c.UserLowId == id || c.UserHighId == id))
            .Select(c => c.UserLowId == id ? c.UserHighId : c.UserLowId)
            .ToListAsync();
        // Send only an invalidation. REST rechecks the current relationship before revealing presence.
        if (peers.Count > 0) await Clients.Users(peers).SendAsync("UserStatusChanged");
    }
}
