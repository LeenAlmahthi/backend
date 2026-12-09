using TrackUp.Api_.Domain.Model.Hackathon;

public class Teams
{
    public Guid Id { get; set; }
    public Guid HackthonId { get; set; }

    public string OwnerId { get; set; } = string.Empty;

    public string TeamName { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;

    public string LanguageCode { get; set; } = "en";

    public ICollection<TeamITFields> Skills { get; set; }
        = new List<TeamITFields>();
    public ICollection<TeamMember> TeamMembers { get; set; }
    = new List<TeamMember>();
    public int TeamSize { get; set; }
}