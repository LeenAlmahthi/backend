using TrackUp.Api_.Application.DTOS.Chat;

namespace TrackUp.Api_.Application.Interfaces.Chat;

public interface IMessageService
{
    Task MarkReadAsync(Guid conversationId, string viewer, Guid throughId);
    Task<MessageResponse> SendMessageAsync(Guid conversationId, string senderId, Guid clientMessageId, string content);
    Task<List<MessageResponse>> GetConversationMessagesAsync(Guid conversationId, string currentUserId);
}
