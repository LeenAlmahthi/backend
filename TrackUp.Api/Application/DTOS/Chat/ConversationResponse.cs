namespace TrackUp.Api_.Application.DTOS.Chat
{
    public class ConversationResponse
    {
        public Guid Id { get; set; }

        public string OtherUserId { get; set; } = null!;

        public string OtherUserName { get; set; } = null!;

        public DateTime CreatedAt { get; set; }
    }
}
