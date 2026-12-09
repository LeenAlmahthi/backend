namespace TrackUp.Api_.Application.DTOS.Profile;

public sealed class PublicProfileTeamResponse
{
    public Guid Id { get; init; }
    public string TeamName { get; init; } = string.Empty;
    public Guid HackathonId { get; init; }
    public string HackathonTitle { get; init; } = string.Empty;
    public string Role { get; init; } = string.Empty;
    public int MemberCount { get; init; }
    public int TeamSize { get; init; }
    public bool EventEligible { get; init; }
}
