namespace TrackUp.Api_.Application.DTOS.Admin;

public class AdminUserDto
{
    public bool EmailConfirmed { get; set; }
    public string Id { get; set; } = string.Empty;
    public string? Email { get; set; }
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string? Bio { get; set; }
    public string? ProfessionalPosition { get; set; }
    public string? LinkedInUrl { get; set; }
    public string? GitHubUrl { get; set; }
    public string? PortfolioUrl { get; set; }
    public string AccountStatus { get; set; } = string.Empty;
    public IList<string> Roles { get; set; } = new List<string>();
}