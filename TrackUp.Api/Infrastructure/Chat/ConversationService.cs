using Microsoft.EntityFrameworkCore;
using Npgsql;
using TrackUp.Api_.Application.DTOS.Chat;
using TrackUp.Api_.Application.Interfaces.Chat;
using TrackUp.Api_.Domain.Model.Chat;
using TrackUp.Api_.Domain.Model.Connections;
using TrackUp.Api_.Infrastructure.Data;

namespace TrackUp.Api_.Infrastructure.Services.Chat;

public sealed class ConversationService(TrackUpDataContext context) : IConversationService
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
        return await context.Conversations
            .AsNoTracking()
            .Where(x => x.UserOneId == currentUserId || x.UserTwoId == currentUserId)
            .OrderByDescending(x => x.Messages
                .Select(message => (DateTime?)message.SentAt)
                .Max() ?? x.CreatedAt)
            .Select(x => new ConversationListItemResponse
            {
                Id = x.Id,
                OtherUserId = x.UserOneId == currentUserId ? x.UserTwoId : x.UserOneId,
                OtherUserName = x.UserOneId == currentUserId
                    ? $"{x.UserTwo.FirstName} {x.UserTwo.LastName}".Trim()
                    : $"{x.UserOne.FirstName} {x.UserOne.LastName}".Trim(),
                CreatedAt = x.CreatedAt,
                LastMessage = x.Messages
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
    }

    private static (string LowId, string HighId) OrderPair(string firstId, string secondId) =>
        string.CompareOrdinal(firstId, secondId) < 0
            ? (firstId, secondId)
            : (secondId, firstId);
}
