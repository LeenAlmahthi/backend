namespace TrackUp.Api_.Application.DTOS.Chat;

public sealed class ConversationListItemResponse
{
    public Guid Id { get; set; }
    public string OtherUserId { get; set; } = null!;
    public string? OtherUserAvatarUrl { get; set; }
    public string OtherUserName { get; set; } = null!;
    public string PeerState { get; set; } = null!;
    public int UnreadCount { get; set; }
    public bool IsOnline { get; set; }
    public DateTime CreatedAt { get; set; }
    public LastMessageResponse? LastMessage { get; set; }
}
