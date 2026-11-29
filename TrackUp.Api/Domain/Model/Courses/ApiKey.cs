using TrackUp.Api_.Domain.Model;

namespace TrackUp.Api_.Domain.Model.Courses;

public class ApiKey
{
    public Guid Id { get; set; }
    public string Label { get; set; } = string.Empty;
    public string KeyPrefix { get; set; } = string.Empty;
    public string KeyHash { get; set; } = string.Empty;
    public string AccessScope { get; set; } = string.Empty;
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset? RevokedAt { get; set; }
    public string? CreatedBy { get; set; }
    public ApplicationUser? CreatedByUser { get; set; }
}
