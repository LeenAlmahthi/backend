using TrackUp.Api_.Domain.Model;

public class SavedHackathon
{
    public string UserId { get; set; } = string.Empty;
    public Guid HackathonId { get; set; }
    public DateTimeOffset SavedAt { get; set; }

    public ApplicationUser User { get; set; } = null!;
    public Hackathons Hackathon { get; set; } = null!;
}