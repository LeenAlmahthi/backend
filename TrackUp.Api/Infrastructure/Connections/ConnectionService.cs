using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using TrackUp.Api_.Application.DTOS.Connections;
using TrackUp.Api_.Application.Interfaces.Connections;
using TrackUp.Api_.Domain.Model;
using TrackUp.Api_.Domain.Model.Connections;
using TrackUp.Api_.Infrastructure.Data;
using TrackUp.Api_.Presentation.Hubs;

namespace TrackUp.Api_.Infrastructure.Connections;

public sealed class ConnectionService(
    TrackUpDataContext context,
    IHubContext<ChatHub> chatHub,
    TrackUp.Api_.Infrastructure.Presence.PresenceTracker presence,
    ILogger<ConnectionService> logger) : IConnectionService
{
    public async Task<ConnectionResponse> SendRequestAsync(string currentUserId, string otherUserId)
    {
        if (string.IsNullOrWhiteSpace(otherUserId) || currentUserId == otherUserId)
            throw new ArgumentException("You cannot send a connection request to yourself.");

        await GetEligibleUsersAsync(currentUserId, otherUserId);
        await using var transaction = await context.Database.BeginTransactionAsync();
        var (lowId, highId) = OrderPair(currentUserId, otherUserId);
        var connection = await context.Connections
            .AsNoTracking()
            .SingleOrDefaultAsync(x => x.UserLowId == lowId && x.UserHighId == highId);

        if (connection is not null)
        {
            connection = await LockConnectionAsync(lowId, highId)
                ?? throw new InvalidOperationException("The connection could not be found.");

            if (connection.Status == ConnectionStatuses.Accepted ||
                connection.Status == ConnectionStatuses.Pending)
            {
                await transaction.CommitAsync();
                return await MapResponseAsync(connection, currentUserId);
            }

            connection.RequestedBy = currentUserId;
            connection.Status = ConnectionStatuses.Pending;
            connection.RequestCycleId = Guid.NewGuid();
            connection.RequestedAt = DateTime.UtcNow;
            connection.RespondedAt = null;
            connection.UpdatedAt = DateTime.UtcNow;
            await context.SaveChangesAsync();
        }
        else
        {
            connection = new Connection
            {
                Id = Guid.NewGuid(),
                UserLowId = lowId,
                UserHighId = highId,
                RequestedBy = currentUserId,
                Status = ConnectionStatuses.Pending,
                RequestCycleId = Guid.NewGuid(),
                RequestedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };

            context.Connections.Add(connection);
            try
            {
                await context.SaveChangesAsync();
            }
            catch (DbUpdateException ex) when (IsUniqueViolation(ex))
            {
                await transaction.RollbackAsync();
                await transaction.DisposeAsync();
                context.Entry(connection).State = EntityState.Detached;
                var existing = await context.Connections
                    .SingleAsync(x => x.UserLowId == lowId && x.UserHighId == highId);
                return await MapResponseAsync(existing, currentUserId);
            }
        }

        await transaction.CommitAsync();
        var response = await MapResponseAsync(connection, currentUserId);
        await NotifyParticipantsAsync(connection, currentUserId, response);
        return response;
    }

    public async Task<List<ConnectionResponse>> GetMyConnectionsAsync(string currentUserId)
    {
        var connections = await context.Connections
            .AsNoTracking()
            .Where(x => x.UserLowId == currentUserId || x.UserHighId == currentUserId)
            .OrderByDescending(x => x.UpdatedAt)
            .ToListAsync();

        var otherUserIds = connections
            .Select(x => GetOtherUserId(x, currentUserId))
            .Distinct()
            .ToList();

        var peers = await context.Users
            .Where(x => otherUserIds.Contains(x.Id))
            .Select(x => new
            {
                x.Id, Name = (x.FirstName + " " + x.LastName).Trim(),
                AvatarUrl = x.AccountStatus == "deleted" || x.AvatarMedia == null
                    ? null : "/media/" + x.AvatarMedia.StorageKey
            })
            .ToDictionaryAsync(x => x.Id);

        return connections.Select(x => new ConnectionResponse
        {
            Id = x.Id,
            RequestCycleId = x.RequestCycleId,
            IsOnline = x.Status == ConnectionStatuses.Accepted ? presence.IsOnline(GetOtherUserId(x, currentUserId)) : null,
            OtherUserId = GetOtherUserId(x, currentUserId),
            OtherUserName = peers.GetValueOrDefault(GetOtherUserId(x, currentUserId))?.Name ?? "Unavailable user",
            OtherUserAvatarUrl = peers.GetValueOrDefault(GetOtherUserId(x, currentUserId))?.AvatarUrl,
            Status = x.Status,
            IsIncoming = x.RequestedBy != currentUserId,
            RequestedAt = x.RequestedAt,
            RespondedAt = x.RespondedAt
        }).ToList();
    }

    public async Task<ConnectionResponse> AcceptRequestAsync(string currentUserId, Guid connectionId, Guid cycleId)
    {
        await using var transaction = await context.Database.BeginTransactionAsync();
        var connection = await GetConnectionForUpdateAsync(connectionId);
        EnsureRecipient(connection, currentUserId);
        EnsureCycle(connection, cycleId);

        if (connection.Status == ConnectionStatuses.Accepted)
        {
            await transaction.CommitAsync();
            return await MapResponseAsync(connection, currentUserId);
        }
        if (connection.Status != ConnectionStatuses.Pending)
            throw new InvalidOperationException("This connection request is no longer pending.");

        await GetEligibleUsersAsync(connection.UserLowId, connection.UserHighId);
        connection.Status = ConnectionStatuses.Accepted;
        connection.RespondedAt = DateTime.UtcNow;
        connection.UpdatedAt = DateTime.UtcNow;
        await context.SaveChangesAsync();
        await transaction.CommitAsync();

        var response = await MapResponseAsync(connection, currentUserId);
        await NotifyParticipantsAsync(connection, currentUserId, response);
        return response;
    }

    public async Task<ConnectionResponse> RejectRequestAsync(string currentUserId, Guid connectionId, Guid cycleId)
    {
        await using var transaction = await context.Database.BeginTransactionAsync();
        var connection = await GetConnectionForUpdateAsync(connectionId);
        EnsureRecipient(connection, currentUserId);
        EnsureCycle(connection, cycleId);

        if (connection.Status == ConnectionStatuses.Rejected)
        {
            await transaction.CommitAsync();
            return await MapResponseAsync(connection, currentUserId);
        }
        if (connection.Status != ConnectionStatuses.Pending)
            throw new InvalidOperationException("This connection request is no longer pending.");

        connection.Status = ConnectionStatuses.Rejected;
        connection.RespondedAt = DateTime.UtcNow;
        connection.UpdatedAt = DateTime.UtcNow;
        await context.SaveChangesAsync();
        await transaction.CommitAsync();

        var response = await MapResponseAsync(connection, currentUserId);
        await NotifyParticipantsAsync(connection, currentUserId, response);
        return response;
    }

    public async Task<ConnectionResponse> CancelOrDisconnectAsync(string currentUserId, Guid connectionId, Guid cycleId, string expectedStatus)
    {
        await using var transaction = await context.Database.BeginTransactionAsync();
        var connection = await GetConnectionForUpdateAsync(connectionId);
        EnsureParticipant(connection, currentUserId);
        EnsureCycle(connection, cycleId);
        var alreadyRemoved = (expectedStatus, connection.Status) is
            (ConnectionStatuses.Pending, ConnectionStatuses.Cancelled) or
            (ConnectionStatuses.Accepted, ConnectionStatuses.Disconnected);
        if (expectedStatus is not (ConnectionStatuses.Pending or ConnectionStatuses.Accepted) ||
            (connection.Status != expectedStatus && !alreadyRemoved))
            throw new InvalidOperationException("This relationship changed. Refresh and try again.");

        if (connection.Status == ConnectionStatuses.Pending)
        {
            if (connection.RequestedBy != currentUserId)
                throw new InvalidOperationException("Only the sender can cancel a pending request.");
            connection.Status = ConnectionStatuses.Cancelled;
        }
        else if (connection.Status == ConnectionStatuses.Accepted)
        {
            connection.Status = ConnectionStatuses.Disconnected;
        }
        else if (connection.Status is ConnectionStatuses.Cancelled or ConnectionStatuses.Disconnected)
        {
            await transaction.CommitAsync();
            return await MapResponseAsync(connection, currentUserId);
        }
        else
        {
            throw new InvalidOperationException("This connection cannot be removed in its current state.");
        }

        connection.RespondedAt = DateTime.UtcNow;
        connection.UpdatedAt = DateTime.UtcNow;
        await context.SaveChangesAsync();
        await transaction.CommitAsync();

        var response = await MapResponseAsync(connection, currentUserId);
        await NotifyParticipantsAsync(connection, currentUserId, response);
        return response;
    }

    private async Task<Connection> GetConnectionForUpdateAsync(Guid connectionId)
    {
        var connection = await context.Connections
            .AsNoTracking()
            .Where(x => x.Id == connectionId)
            .Select(x => new { x.UserLowId, x.UserHighId })
            .SingleOrDefaultAsync();

        if (connection is null)
            throw new KeyNotFoundException("Connection request not found.");

        return await LockConnectionAsync(connection.UserLowId, connection.UserHighId)
            ?? throw new KeyNotFoundException("Connection request not found.");
    }

    private Task<Connection?> LockConnectionAsync(string lowId, string highId) =>
        context.Connections
            .FromSqlInterpolated($"SELECT * FROM \"Connections\" WHERE \"UserLowId\" = {lowId} AND \"UserHighId\" = {highId} FOR UPDATE")
            .SingleOrDefaultAsync();

    private async Task<List<ApplicationUser>> GetEligibleUsersAsync(string firstUserId, string secondUserId)
    {
        var users = await context.Users
            .Where(x => x.Id == firstUserId || x.Id == secondUserId)
            .ToListAsync();

        if (users.Count != 2 || users.Any(x => x.AccountStatus != "active" || !x.EmailConfirmed))
            throw new InvalidOperationException("Both users must have active, verified accounts.");

        return users;
    }

    private async Task<ConnectionResponse> MapResponseAsync(Connection connection, string currentUserId)
    {
        var otherUserId = GetOtherUserId(connection, currentUserId);
        var otherUser = await context.Users
            .Where(x => x.Id == otherUserId)
            .Select(x => new
            {
                x.FirstName, x.LastName,
                AvatarUrl = x.AccountStatus == "deleted" || x.AvatarMedia == null
                    ? null : "/media/" + x.AvatarMedia.StorageKey
            })
            .SingleOrDefaultAsync();

        return new ConnectionResponse
        {
            Id = connection.Id,
            RequestCycleId = connection.RequestCycleId,
            IsOnline = connection.Status == ConnectionStatuses.Accepted ? presence.IsOnline(otherUserId) : null,
            OtherUserId = otherUserId,
            OtherUserAvatarUrl = otherUser?.AvatarUrl,
            OtherUserName = otherUser is null ? "Unavailable user" : $"{otherUser.FirstName} {otherUser.LastName}".Trim(),
            Status = connection.Status,
            IsIncoming = connection.RequestedBy != currentUserId,
            RequestedAt = connection.RequestedAt,
            RespondedAt = connection.RespondedAt
        };
    }

    private async Task NotifyParticipantsAsync(Connection c, string userId, ConnectionResponse actorResponse)
    {
        try
        {
            var peerId = GetOtherUserId(c, userId);
            var peerResponse = await MapResponseAsync(c, peerId);
            await Task.WhenAll(
                chatHub.Clients.User(userId).SendAsync("ConnectionUpdated", actorResponse),
                chatHub.Clients.User(peerId).SendAsync("ConnectionUpdated", peerResponse));
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Failed to deliver connection update for {ConnectionId}.", c.Id);
        }
    }

    private static void EnsureCycle(Connection c, Guid cycleId)
    {
        if (cycleId == Guid.Empty || cycleId != c.RequestCycleId)
            throw new InvalidOperationException("This request has changed. Refresh and try again.");
    }

    private static void EnsureParticipant(Connection connection, string userId)
    {
        if (connection.UserLowId != userId && connection.UserHighId != userId)
            throw new KeyNotFoundException("Connection request not found.");
    }

    private static void EnsureRecipient(Connection connection, string userId)
    {
        EnsureParticipant(connection, userId);
        if (connection.RequestedBy == userId)
            throw new InvalidOperationException("Only the recipient can respond to this request.");
    }

    private static string GetOtherUserId(Connection connection, string userId) =>
        connection.UserLowId == userId ? connection.UserHighId : connection.UserLowId;

    private static (string LowId, string HighId) OrderPair(string firstId, string secondId) =>
        string.CompareOrdinal(firstId, secondId) < 0
            ? (firstId, secondId)
            : (secondId, firstId);

    private static bool IsUniqueViolation(DbUpdateException exception) =>
        exception.InnerException is PostgresException postgresException &&
        postgresException.SqlState == PostgresErrorCodes.UniqueViolation;
}
