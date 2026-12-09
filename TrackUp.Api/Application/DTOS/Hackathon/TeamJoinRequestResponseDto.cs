namespace TrackUp.Api_.Application.DTOS.Hackathon
{
    public class TeamJoinRequestResponseDto
    {
        public Guid Id { get; set; }
        public Guid TeamId { get; set; }
        public string TeamName { get; set; } = string.Empty;
        public Guid HackathonId { get; set; }
        public string HackathonTitle { get; set; } = string.Empty;
        public string OwnerId { get; set; } = string.Empty;
        public string? RequesterAvatarUrl { get; set; }
        public bool EventVisible { get; set; }
        public bool EventEligible { get; set; }
        public bool CanAccept { get; set; }

        public string RequesterUserId { get; set; } = string.Empty;
        public string RequesterName { get; set; } = string.Empty;

        public Guid ITFieldId { get; set; }
        public string ITFieldName { get; set; } = string.Empty;

        public string? Note { get; set; }
        public string Status { get; set; } = string.Empty;

        public DateTime CreatedAt { get; set; }
    }
}
