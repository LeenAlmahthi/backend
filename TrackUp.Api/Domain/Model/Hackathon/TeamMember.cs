namespace TrackUp.Api_.Domain.Model.Hackathon
{
    public class TeamMember
    {
        public Guid TeamId { get; set; }
        public string UserId { get; set; } = string.Empty;

        public DateTime JoinedAt { get; set; } = DateTime.UtcNow;

        public Teams Team { get; set; } = null!;
        public ApplicationUser User { get; set; } = null!;
    }
}
