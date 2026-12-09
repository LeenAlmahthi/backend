namespace TrackUp.Api_.Application.DTOS.Hackathon
{
    public class UpdateHackathonTranslationDto
    {
        public string LanguageCode { get; set; } = string.Empty;

        public string? Title { get; set; }
        public string? Description { get; set; }
        public string? Organizer { get; set; }
        public string? Location { get; set; }
        public string? Prizes { get; set; }
    }
}
