namespace TrackUp.Api_.Application.DTOS.Hackathon
{
    public class HackathonQueryResponseDto
    {
        public List<PublicHackathonResponseDto> Items { get; set; } = [];
        public int TotalCount { get; set; }
        public int PageNumber { get; set; }
        public int PageSize { get; set; }
    }
}
