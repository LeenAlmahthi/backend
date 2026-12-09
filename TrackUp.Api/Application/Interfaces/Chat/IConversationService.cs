using TrackUp.Api_.Application.DTOS.Chat;

namespace TrackUp.Api_.Application.Interfaces.Chat
{
    public interface IConversationService
    {
        Task<ConversationResponse> GetOrCreateConversationAsync(
    string currentUserId,
    string otherUserId);
        
        Task<List<ConversationListItemResponse>> GetMyConversationsAsync(
            string currentUserId);

    }
}
