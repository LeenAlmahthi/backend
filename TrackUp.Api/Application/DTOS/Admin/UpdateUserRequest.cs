using System.ComponentModel.DataAnnotations;

namespace TrackUp.Api_.Application.DTOS.Admin;

public class UpdateUserRequest
{
    [Required, MaxLength(100)]
    public string FirstName { get; set; } = string.Empty;

    [Required, MaxLength(100)]
    public string LastName { get; set; } = string.Empty;

    [MaxLength(500)]
    public string? Bio { get; set; }

    [MaxLength(150)]
    public string? ProfessionalPosition { get; set; }

    [Url]
    public string? LinkedInUrl { get; set; }

    [Url]
    public string? GitHubUrl { get; set; }

    [Url]
    public string? PortfolioUrl { get; set; }

    [MaxLength(500)] public string? Reason { get; set; }

    [RegularExpression("^(active|suspended)$")]
    public string AccountStatus { get; set; } = "active";
}