namespace TrackUp.Api_.Application.DTOS.Chat;

public sealed class MessageResponse
{
    public Guid Id { get; set; }
    public Guid ConversationId { get; set; }
    public Guid ClientMessageId { get; set; }
    public string Content { get; set; } = null!;
    public string SenderId { get; set; } = null!;
    public string SenderName { get; set; } = null!;
    public DateTime SentAt { get; set; }
}
