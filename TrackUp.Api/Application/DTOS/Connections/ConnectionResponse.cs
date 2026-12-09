namespace TrackUp.Api_.Application.DTOS.Connections;

public sealed class ConnectionResponse
{
    public Guid Id { get; set; }
    public string OtherUserId { get; set; } = null!;
    public string OtherUserName { get; set; } = null!;
    public string Status { get; set; } = null!;
    public bool IsIncoming { get; set; }
    public DateTime RequestedAt { get; set; }
    public DateTime? RespondedAt { get; set; }
}
