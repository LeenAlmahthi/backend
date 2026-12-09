using TrackUp.Api_.Domain.Model.Hackathon;

namespace TrackUp.Api_.Application.DTOS.Hackathon
{
    public class TeamsDtos
    {
        public Guid HackthonId { get; set; }
        public string TeamName { get; set; }
        public string TeamsDetails { get; set; }
        public ICollection<TeamSkillDto> Skills { get; set; } = new List<TeamSkillDto>();
        public int TeamSize { get; set; }
    }
}
