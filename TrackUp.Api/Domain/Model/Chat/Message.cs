namespace TrackUp.Api_.Domain.Model.Chat;

public class Message
{
    public Guid Id { get; set; }
    public Guid ClientMessageId { get; set; }
    public bool IsRead { get; set; }
    public string Content { get; set; } = null!;
    public DateTime SentAt { get; set; } = DateTime.UtcNow;

    public Guid ConversationId { get; set; }
    public Conversation Conversation { get; set; } = null!;

    public string SenderId { get; set; } = null!;
    public ApplicationUser Sender { get; set; } = null!;
}
