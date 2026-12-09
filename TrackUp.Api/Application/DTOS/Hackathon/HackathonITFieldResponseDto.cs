namespace TrackUp.Api_.Application.DTOS.Hackathon
{
    public class HackathonITFieldResponseDto
    {
        public Guid Id { get; set; }
        public string Code { get; set; } = string.Empty;
        public string NameEn { get; set; } = string.Empty;
        public string? NameAr { get; set; }
        public string? NameFr { get; set; }
    }
}
