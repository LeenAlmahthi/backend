using System.ComponentModel.DataAnnotations;

namespace TrackUp.Api_.Application.DTOS.Hackathon
{
    public class CreateHackathonTranslationDto
    {
        [Required]
        public string LanguageCode { get; set; } = string.Empty;

        [Required]
        public string Title { get; set; } = string.Empty;

        [Required]
        public string Description { get; set; } = string.Empty;

        [Required]
        public string Organizer { get; set; } = string.Empty;

        public string? Location { get; set; }

        public string? Prizes { get; set; }
    }
}
