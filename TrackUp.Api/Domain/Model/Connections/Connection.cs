namespace TrackUp.Api_.Domain.Model.Connections;

public static class ConnectionStatuses
{
    public const string Pending = "pending";
    public const string Accepted = "accepted";
    public const string Rejected = "rejected";
    public const string Cancelled = "cancelled";
    public const string Disconnected = "disconnected";
}

public sealed class Connection
{
    public Guid Id { get; set; }

    // The IDs are stored in a stable order so A-B and B-A use one row.
    public string UserLowId { get; set; } = null!;
    public string UserHighId { get; set; } = null!;

    public string RequestedBy { get; set; } = null!;
    public string Status { get; set; } = ConnectionStatuses.Pending;
    public Guid RequestCycleId { get; set; }
    public DateTime RequestedAt { get; set; }
    public DateTime? RespondedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}
