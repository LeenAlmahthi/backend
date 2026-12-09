namespace TrackUp.Api_.Application.DTOS.Chat;

public sealed class LastMessageResponse
{
    public Guid Id { get; set; }
    public string Content { get; set; } = null!;
    public string SenderId { get; set; } = null!;
    public DateTime SentAt { get; set; }
}
