using System.ComponentModel.DataAnnotations;

namespace TrackUp.Api_.Application.DTOS.Profile;

public sealed class UpdateMyProfileRequest
{
    [Required, StringLength(80, MinimumLength = 1)]
    public string FirstName { get; set; } = string.Empty;

    [Required, StringLength(80, MinimumLength = 1)]
    public string LastName { get; set; } = string.Empty;

    [StringLength(500)]
    public string? Bio { get; set; }

    [StringLength(150)]
    public string? ProfessionalPosition { get; set; }

    [Url]
    public string? LinkedInUrl { get; set; }

    [Url]
    public string? GitHubUrl { get; set; }

    [Url]
    public string? PortfolioUrl { get; set; }

    public Guid? AvatarMediaId { get; set; }

    public List<Guid> ITFieldIds { get; set; } = [];
}
