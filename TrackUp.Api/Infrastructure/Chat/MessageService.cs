using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using TrackUp.Api_.Application.DTOS.Chat;
using TrackUp.Api_.Application.Interfaces.Chat;
using TrackUp.Api_.Domain.Model.Chat;
using TrackUp.Api_.Domain.Model.Connections;
using TrackUp.Api_.Infrastructure.Data;
using TrackUp.Api_.Presentation.Hubs;

namespace TrackUp.Api_.Application.Services.Chat;

public sealed class MessageService(
    IHubContext<ChatHub> chatHub,
    TrackUpDataContext context,
    ILogger<MessageService> logger) : IMessageService
{
    public async Task<MessageResponse> SendMessageAsync(
        Guid conversationId,
        string senderId,
        Guid clientMessageId,
        string content)
    {
        if (clientMessageId == Guid.Empty)
            throw new ArgumentException("Client message ID is required.");

        if (string.IsNullOrWhiteSpace(content))
            throw new ArgumentException("Message content cannot be empty.");

        content = content.Trim();
        if (content.Length > 2000)
            throw new ArgumentException("Message cannot exceed 2000 characters.");

        // A retry after a successful save must return the original message,
        // even if the connection was disconnected after the first attempt.
        var existingMessage = await context.Messages
            .AsNoTracking()
            .Where(x => x.SenderId == senderId && x.ClientMessageId == clientMessageId)
            .Select(x => new { x.Id, x.ConversationId, x.Content, x.SenderId, x.SentAt })
            .SingleOrDefaultAsync();

        if (existingMessage is not null)
        {
            if (existingMessage.ConversationId != conversationId || existingMessage.Content != content)
                throw new InvalidOperationException("This client message ID was already used for a different message.");

            return await BuildResponseAsync(existingMessage.Id);
        }

        Message message;
        string recipientId;
        string senderName;

        await using (var transaction = await context.Database.BeginTransactionAsync())
        {
            var conversation = await context.Conversations
                .SingleOrDefaultAsync(x => x.Id == conversationId &&
                    (x.UserOneId == senderId || x.UserTwoId == senderId));

            if (conversation is null)
                throw new KeyNotFoundException("Conversation not found.");

            recipientId = conversation.UserOneId == senderId
                ? conversation.UserTwoId
                : conversation.UserOneId;

            var (lowId, highId) = OrderPair(senderId, recipientId);
            var connection = await context.Connections
                .FromSqlInterpolated($"SELECT * FROM \"Connections\" WHERE \"UserLowId\" = {lowId} AND \"UserHighId\" = {highId} FOR UPDATE")
                .SingleOrDefaultAsync();

            // Recheck after taking the pair lock so simultaneous retries cannot insert duplicates.
            // Do this before checking the current relationship state: a retry of a message
            // saved before a later disconnect must still return its original result.
            var messageFromRetry = await context.Messages
                .AsNoTracking()
                .Where(x => x.SenderId == senderId && x.ClientMessageId == clientMessageId)
                .Select(x => new { x.Id, x.ConversationId, x.Content })
                .SingleOrDefaultAsync();

            if (messageFromRetry is not null)
            {
                if (messageFromRetry.ConversationId != conversationId || messageFromRetry.Content != content)
                    throw new InvalidOperationException("This client message ID was already used for a different message.");

                await transaction.CommitAsync();
                return await BuildResponseAsync(messageFromRetry.Id);
            }

            if (connection is null || connection.Status != ConnectionStatuses.Accepted)
                throw new InvalidOperationException("You can only message an accepted connection.");

            var eligibleUsers = await context.Users
                .Where(x => x.Id == senderId || x.Id == recipientId)
                .Select(x => new { x.Id, x.AccountStatus, x.EmailConfirmed, x.FirstName, x.LastName })
                .ToListAsync();

            if (eligibleUsers.Count != 2 || eligibleUsers.Any(x => x.AccountStatus != "active" || !x.EmailConfirmed))
                throw new InvalidOperationException("Both users must have active, verified accounts to exchange messages.");

            var sender = eligibleUsers.Single(x => x.Id == senderId);
            senderName = $"{sender.FirstName} {sender.LastName}".Trim();
            message = new Message
            {
                Id = Guid.NewGuid(),
                ClientMessageId = clientMessageId,
                ConversationId = conversationId,
                SenderId = senderId,
                Content = content,
                SentAt = DateTime.UtcNow
            };

            context.Messages.Add(message);
            await context.SaveChangesAsync();
            await transaction.CommitAsync();
        }

        var response = new MessageResponse
        {
            Id = message.Id, ConversationId = conversationId, ClientMessageId = clientMessageId,
            Content = content, SenderId = senderId, SenderName = senderName, SentAt = message.SentAt
        };

        // Notify all active SignalR connections belonging to both participants.
        // The REST response and this event can both reach the sender; the client
        // should de-duplicate by Message.Id.
        try
        {
            await chatHub.Clients.Users(new[] { senderId, recipientId })
                .SendAsync("ReceiveMessage", response);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Message {MessageId} was saved, but real-time delivery failed.", message.Id);
        }

        return response;
    }

    public async Task MarkReadAsync(Guid conversationId, string viewer, Guid throughId)
    {
        // Acknowledge incoming messages only through the last displayed message.
        var changed = await context.Database.ExecuteSqlInterpolatedAsync($"""
            UPDATE "Messages" AS m SET "IsRead" = TRUE
            FROM "Conversations" AS c, "Messages" AS anchor
            WHERE c."Id" = {conversationId} AND m."ConversationId" = c."Id"
              AND (c."UserOneId" = {viewer} OR c."UserTwoId" = {viewer})
              AND anchor."Id" = {throughId} AND anchor."ConversationId" = c."Id"
              AND m."SenderId" <> {viewer} AND NOT m."IsRead"
              AND (m."SentAt", m."Id") <= (anchor."SentAt", anchor."Id")
            """);
        if (changed > 0)
        {
            try { await chatHub.Clients.User(viewer).SendAsync("InboxReadChanged"); }
            catch (Exception ex) { logger.LogWarning(ex, "Could not broadcast the inbox update."); }
        }
    }

    public async Task<List<MessageResponse>> GetConversationMessagesAsync(
        Guid conversationId,
        string currentUserId)
    {
        var isParticipant = await context.Conversations
            .AnyAsync(x => x.Id == conversationId &&
                (x.UserOneId == currentUserId || x.UserTwoId == currentUserId));

        if (!isParticipant)
            throw new KeyNotFoundException("Conversation not found.");

        return await context.Messages
            .AsNoTracking()
            .Where(x => x.ConversationId == conversationId)
            .OrderBy(x => x.SentAt)
            .ThenBy(x => x.Id)
            .Select(x => new MessageResponse
            {
                Id = x.Id,
                ConversationId = x.ConversationId,
                ClientMessageId = x.ClientMessageId,
                Content = x.Content,
                SenderId = x.SenderId,
                SenderName = $"{x.Sender.FirstName} {x.Sender.LastName}".Trim(),
                SentAt = x.SentAt
            })
            .ToListAsync();
    }

    private Task<MessageResponse> BuildResponseAsync(Guid messageId) => context.Messages
        .AsNoTracking()
        .Where(x => x.Id == messageId)
        .Select(x => new MessageResponse
        {
            Id = x.Id,
            ConversationId = x.ConversationId,
            ClientMessageId = x.ClientMessageId,
            Content = x.Content,
            SenderId = x.SenderId,
            SenderName = $"{x.Sender.FirstName} {x.Sender.LastName}".Trim(),
            SentAt = x.SentAt
        })
        .SingleAsync();

    private static (string LowId, string HighId) OrderPair(string firstId, string secondId) =>
        string.CompareOrdinal(firstId, secondId) < 0
            ? (firstId, secondId)
            : (secondId, firstId);
}
