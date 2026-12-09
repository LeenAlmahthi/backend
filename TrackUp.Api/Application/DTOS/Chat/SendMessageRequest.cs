namespace TrackUp.Api_.Application.DTOS.Chat;

public sealed class SendMessageRequest
{
    public Guid ClientMessageId { get; set; }
    public string Content { get; set; } = string.Empty;
}
