using TrackUp.Api_.Domain.Model.Courses;

namespace TrackUp.Api_.Domain.Model.Hackathon
{
    public class TeamITFields
    {
        public Guid Id { get; set; }
        public Guid HackthonId { get; set; }
        public Guid TeamId { get; set; }
        public Guid ITFieldId { get; set; }
        public Teams Team { get; set; }
        public ITField ITField { get; set; }
        public string Description { get; set; }

    }
}
