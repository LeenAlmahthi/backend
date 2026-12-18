using Microsoft.EntityFrameworkCore;
using Npgsql;
using TrackUp.Api_.Infrastructure.Presence;
using TrackUp.Api_.Application.DTOS.Chat;
using TrackUp.Api_.Application.Interfaces.Chat;
using TrackUp.Api_.Domain.Model.Chat;
using TrackUp.Api_.Domain.Model.Connections;
using TrackUp.Api_.Infrastructure.Data;

namespace TrackUp.Api_.Infrastructure.Services.Chat;

public sealed class ConversationService(TrackUpDataContext context, PresenceTracker presence) : IConversationService
{
    public async Task<ConversationResponse> GetOrCreateConversationAsync(
        string currentUserId,
        string otherUserId)
    {
        if (string.IsNullOrWhiteSpace(otherUserId) || currentUserId == otherUserId)
            throw new ArgumentException("You cannot create a conversation with yourself.");

        var otherUser = await context.Users
            .Where(x => x.Id == otherUserId)
            .Select(x => new { x.Id, x.FirstName, x.LastName, x.AccountStatus, x.EmailConfirmed })
            .SingleOrDefaultAsync();

        if (otherUser is null)
            throw new KeyNotFoundException("User not found.");

        var (lowId, highId) = OrderPair(currentUserId, otherUserId);
        var conversation = await context.Conversations
            .SingleOrDefaultAsync(x => x.UserOneId == lowId && x.UserTwoId == highId);

        // Existing conversations remain readable after disconnecting.
        // A new conversation can only be created for an accepted connection.
        if (conversation is null)
        {
            await using var transaction = await context.Database.BeginTransactionAsync();
            var connection = await context.Connections
                .FromSqlInterpolated($"SELECT * FROM \"Connections\" WHERE \"UserLowId\" = {lowId} AND \"UserHighId\" = {highId} FOR UPDATE")
                .SingleOrDefaultAsync();

            if (connection?.Status != ConnectionStatuses.Accepted)
                throw new InvalidOperationException("You can only start a chat with an accepted connection.");

            if (otherUser.AccountStatus != "active" || !otherUser.EmailConfirmed)
                throw new InvalidOperationException("The other user is not available for messaging.");

            conversation = new Conversation
            {
                Id = Guid.NewGuid(),
                UserOneId = lowId,
                UserTwoId = highId,
                CreatedAt = DateTime.UtcNow
            };

            context.Conversations.Add(conversation);
            try
            {
                await context.SaveChangesAsync();
                await transaction.CommitAsync();
            }
            catch (DbUpdateException ex) when (
                ex.InnerException is PostgresException postgresException &&
                postgresException.SqlState == PostgresErrorCodes.UniqueViolation)
            {
                await transaction.RollbackAsync();
                await transaction.DisposeAsync();
                context.Entry(conversation).State = EntityState.Detached;
                conversation = await context.Conversations
                    .SingleAsync(x => x.UserOneId == lowId && x.UserTwoId == highId);
            }
        }

        return new ConversationResponse
        {
            Id = conversation.Id,
            OtherUserId = otherUser.Id,
            OtherUserName = $"{otherUser.FirstName} {otherUser.LastName}".Trim(),
            CreatedAt = conversation.CreatedAt
        };
    }

    public async Task<List<ConversationListItemResponse>> GetMyConversationsAsync(string currentUserId)
    {
        var rows = await context.Conversations
            .AsNoTracking()
            .Where(x => x.UserOneId == currentUserId || x.UserTwoId == currentUserId)
            .Join(context.Users, x => x.UserOneId == currentUserId ? x.UserTwoId : x.UserOneId,
                peer => peer.Id, (thread, peer) => new { Thread = thread, Peer = peer })
            .OrderByDescending(pair => pair.Thread.Messages
                .Select(message => (DateTime?)message.SentAt)
                .Max() ?? pair.Thread.CreatedAt)
            .ThenBy(pair => pair.Thread.Id)
            .Select(pair => new ConversationListItemResponse
            {
                Id = pair.Thread.Id,
                OtherUserId = pair.Peer.Id,
                OtherUserAvatarUrl = pair.Peer.AccountStatus == "deleted" || pair.Peer.AvatarMedia == null
                    ? null : "/media/" + pair.Peer.AvatarMedia.StorageKey,
                OtherUserName = pair.Peer.AccountStatus == "deleted" ? "Deleted user"
                    : (pair.Peer.FirstName + " " + pair.Peer.LastName).Trim(),
                PeerState = pair.Peer.AccountStatus == "deleted" ? "deleted"
                    : pair.Peer.AccountStatus != "active" || !pair.Peer.EmailConfirmed ? "suspended"
                    : context.Connections.Any(c => c.UserLowId == pair.Thread.UserOneId
                        && c.UserHighId == pair.Thread.UserTwoId && c.Status == ConnectionStatuses.Accepted)
                        ? "connected" : "disconnected",
                CreatedAt = pair.Thread.CreatedAt,
                UnreadCount = pair.Thread.Messages.Count(m => m.SenderId != currentUserId && !m.IsRead),
                LastMessage = pair.Thread.Messages
                    .OrderByDescending(message => message.SentAt)
                    .ThenByDescending(message => message.Id)
                    .Select(message => new LastMessageResponse
                    {
                        Id = message.Id,
                        Content = message.Content,
                        SenderId = message.SenderId,
                        SentAt = message.SentAt
                    })
                    .FirstOrDefault()
            })
            .ToListAsync();

        foreach (var row in rows)
            row.IsOnline = row.PeerState == "connected" && presence.IsOnline(row.OtherUserId);
        return rows;
    }

    private static (string LowId, string HighId) OrderPair(string firstId, string secondId) =>
        string.CompareOrdinal(firstId, secondId) < 0
            ? (firstId, secondId)
            : (secondId, firstId);
}
