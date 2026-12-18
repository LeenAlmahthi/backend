namespace TrackUp.Api_.Application.DTOS.Profile;

/// <summary>Public profile data returned when an authenticated user views another user.</summary>
public sealed class OtherUserProfileResponse
{
    public string Id { get; init; } = string.Empty;
    public string FirstName { get; init; } = string.Empty;
    public string LastName { get; init; } = string.Empty;
    public string AccountStatus { get; init; } = "active";
    public List<PublicProfileTeamResponse> Teams { get; init; } = [];
    public string? AvatarUrl { get; init; }
    public string? Bio { get; init; }
    public string? ProfessionalPosition { get; init; }
    public string? ActiveRoadmapPosition { get; init; }
    public ProfileLinksResponse Links { get; init; } = new();
    public List<ProfileITFieldResponse> ITFields { get; init; } = [];
    public List<PublicConnectionSummary> Connections { get; init; } = [];
    public int? ConnectionsCount { get; init; }
}

public sealed record PublicConnectionSummary(string Id, string Name, string? Position, string? AvatarUrl);
