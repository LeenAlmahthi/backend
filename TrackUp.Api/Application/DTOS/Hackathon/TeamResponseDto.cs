namespace TrackUp.Api_.Application.DTOS.Hackathon
{ 
        public class TeamResponseDto
        {
            public Guid Id { get; set; }
            public Guid HackathonId { get; set; }
            public string HackathonTitle { get; set; } = string.Empty;
            public bool EventVisible { get; set; }
            public bool EventEligible { get; set; }
            public string OwnerId { get; set; } = string.Empty;
            public string TeamName { get; set; }
            public string Description { get; set; }
            public int TeamSize { get; set; }
        public List<TeamMemberResponseDto> Members { get; set; } = [];
        public ICollection<TeamSkillResponseDto> Skills { get; set; }
        }
    }

