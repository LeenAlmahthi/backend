namespace TrackUp.Api_.Application.DTOS.Chat;

public sealed class ConversationListItemResponse
{
    public Guid Id { get; set; }
    public string OtherUserId { get; set; } = null!;
    public string OtherUserName { get; set; } = null!;
    public DateTime CreatedAt { get; set; }
    public LastMessageResponse? LastMessage { get; set; }
}
