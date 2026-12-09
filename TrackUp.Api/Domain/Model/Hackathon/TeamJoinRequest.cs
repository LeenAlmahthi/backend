using TrackUp.Api_.Domain.Model.Courses;

namespace TrackUp.Api_.Domain.Model.Hackathon
{
    public class TeamJoinRequest
    {
        public Guid Id { get; set; }

        public Guid TeamId { get; set; }
        public string TeamOwnerId { get; set; } = string.Empty;
        public string RequesterUserId { get; set; } = string.Empty;

        public Guid ITFieldId { get; set; }

        public string? Note { get; set; }

        public string Status { get; set; } = "Pending";

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime? RespondedAt { get; set; }

        public Teams Team { get; set; } = null!;
        public ApplicationUser Requester { get; set; } = null!;
        public ITField ITField { get; set; } = null!;
        public ApplicationUser TeamOwner { get; set; } = null!;
    }
}
