using TrackUp.Api_.Domain.Model.Courses;
using TrackUp.Api_.Domain.Model.Hackathon;

public class Hackathons
{
    public Guid Id { get; set; }

    public DateTime RegistrationDeadline { get; set; }
    public string RegistrationStatus { get; set; } = string.Empty;

    public Guid? ImageId { get; set; }
    public MediaFile? ImageMedia { get; set; }

    public string Status { get; set; } = "published";
    public string DeliveryMethod { get; set; } = string.Empty;

    public string Giveaway { get; set; } = string.Empty;
    public string RegistrationUrl { get; set; } = string.Empty;

    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }

    public int TeamSize { get; set; }
    public bool IsPublished { get; set; } = false;

    public bool IsCancelled { get; set; } = false;

    public string? CancellationReason { get; set; }

    public DateTime? CancelledAt { get; set; }

    public ICollection<HackathonTranslation> Translations { get; set; }
        = new List<HackathonTranslation>();

    public ICollection<Teams> Teams { get; set; }
        = new List<Teams>();

    public ICollection<ITField> ITFields { get; set; }
        = new List<ITField>();
}