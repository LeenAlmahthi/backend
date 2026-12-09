namespace TrackUp.Api_.Domain.Model.Hackathon;

public class HackathonTranslation
{
    public Guid HackathonId { get; set; }
    public string LanguageCode { get; set; } = string.Empty;
    public string? Title { get; set; }
    public string? Description { get; set; }
    public string? Organizer { get; set; }
    public string? Location { get; set; }
    public string? Prizes { get; set; }
    public Hackathons Hackathons { get; set; } = null!;
}
