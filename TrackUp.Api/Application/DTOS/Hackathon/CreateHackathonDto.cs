using System.ComponentModel.DataAnnotations;

namespace TrackUp.Api_.Application.DTOS.Hackathon
{
    public class CreateHackathonDto
    {
        [Required]
        public DateTime RegistrationDeadline { get; set; }

        [Required]
        public string RegistrationStatus { get; set; } = string.Empty;

        public Guid? ImageId { get; set; }

        [Required]
        public string Status { get; set; } = "published";

        [Required]
        public string DeliveryMethod { get; set; } = string.Empty;

        public string Giveaway { get; set; } = string.Empty;

        [Required]
        [Url]
        public string RegistrationUrl { get; set; } = string.Empty;

        [Required]
        public DateTime StartDate { get; set; }

        [Required]
        public DateTime EndDate { get; set; }

        [Range(1, int.MaxValue)]
        public int TeamSize { get; set; }

        [Required]
        [MinLength(1)]
        public List<Guid> ITFieldIds { get; set; } = [];

        [Required]
        public List<CreateHackathonTranslationDto> Translations { get; set; } = [];
    }
}
