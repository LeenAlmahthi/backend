namespace TrackUp.Api_.Application.DTOS.Profile;

public sealed class MyProfileResponse
{
    public string Id { get; init; } = string.Empty;
    public string FirstName { get; init; } = string.Empty;
    public string LastName { get; init; } = string.Empty;
    public string Email { get; init; } = string.Empty;
    public Guid? AvatarMediaId { get; init; }
    public string? AvatarUrl { get; init; }
    public string? Bio { get; init; }
    public string? ProfessionalPosition { get; init; }
    public ProfileLinksResponse Links { get; init; } = new();
    public List<ProfileITFieldResponse> ITFields { get; init; } = [];
    // Connections are not implemented in the current backend yet.
    public int? ConnectionsCount { get; init; }
}
