namespace TrackUp.Api_.Application.DTOS.Hackathon
{
    public class UpdateHackathonDto
    {
        public DateTime? RegistrationDeadline { get; set; }
        public string? RegistrationStatus { get; set; }

        public Guid? ImageId { get; set; }

        public string? Status { get; set; }
        public string? DeliveryMethod { get; set; }
        public string? Giveaway { get; set; }
        public string? RegistrationUrl { get; set; }

        public DateTime? StartDate { get; set; }
        public DateTime? EndDate { get; set; }

        public int? TeamSize { get; set; }

        public List<Guid>? ITFieldIds { get; set; }

        public List<UpdateHackathonTranslationDto>? Translations { get; set; }
    }
}
