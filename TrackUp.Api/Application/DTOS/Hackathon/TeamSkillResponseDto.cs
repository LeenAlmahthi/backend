namespace TrackUp.Api_.Application.DTOS.Hackathon
{
    public class TeamSkillResponseDto
    {
        public Guid ITFieldId { get; set; }
        public bool IsActive { get; set; }
        public string ITFieldName { get; set; }
        public string Description { get; set; }
    }
}
