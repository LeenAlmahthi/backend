namespace TrackUp.Api_.Domain.Model.Courses;

public class Course
{
    public Guid Id { get; set; }
    public string TitleEn { get; set; } = string.Empty;
    public string DescriptionEn { get; set; } = string.Empty;
    public string Provider { get; set; } = string.Empty;
    public string CourseType { get; set; } = string.Empty;
    public Guid ITFieldId { get; set; }
    public ITField ITField { get; set; } = null!;
    public string DeliveryMethod { get; set; } = string.Empty;
    public string? Level { get; set; }
    public bool IsFree { get; set; }
    public decimal? Price { get; set; }
    public string? Currency { get; set; }
    public string ExternalUrl { get; set; } = string.Empty;
    public DateTimeOffset? StartsAt { get; set; }
    public DateTimeOffset? EndsAt { get; set; }
    public string? EventTimezone { get; set; }
    public string? Location { get; set; }
    public string? DurationText { get; set; }
    public string? Prerequisites { get; set; }
    public Guid? ImageId { get; set; }
    public MediaFile? ImageMedia { get; set; }
    public bool IsPublished { get; set; } = true;
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
    public ICollection<CourseTranslation> Translations { get; set; } = new List<CourseTranslation>();
    public ICollection<SavedCourse> SavedCourses { get; set; } = new List<SavedCourse>();
    public ICollection<CourseQuestion> Questions { get; set; } = new List<CourseQuestion>();
}
