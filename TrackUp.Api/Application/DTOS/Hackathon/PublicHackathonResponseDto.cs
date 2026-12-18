namespace TrackUp.Api_.Application.DTOS.Hackathon
{
    public class PublicHackathonResponseDto
    {
        public Guid Id { get; set; }

        public DateTime RegistrationDeadline { get; set; }
        public string RegistrationStatus { get; set; } = string.Empty;

        public Guid? ImageId { get; set; }
        public string? LogoUrl { get; set; }
        public string? ImageUrl { get; set; }

        public string Status { get; set; } = string.Empty;
        public bool IsPublished { get; set; }
        public bool IsCancelled { get; set; }

        public string? CancellationReason { get; set; }
        public DateTime? CancelledAt { get; set; }

        public string DeliveryMethod { get; set; } = string.Empty;
        public string Giveaway { get; set; } = string.Empty;
        public string RegistrationUrl { get; set; } = string.Empty;

        public DateTime StartDate { get; set; }
        public DateTime EndDate { get; set; }

        public int TeamSize { get; set; }

        public List<CreateHackathonTranslationDto> Translations { get; set; } = [];

        public List<PublicHackathonITFieldResponseDto> ITFields { get; set; } = [];
    }
}

