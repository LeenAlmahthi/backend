namespace TrackUp.Api_.Application.DTOS.Hackathon
{
    public class TeamMemberResponseDto
    {
        public string UserId { get; set; } = string.Empty;
        public string? AvatarUrl { get; set; }
        public string Name { get; set; } = string.Empty;
    }
}
