namespace TrackUp.Api_.Domain.Model.Courses;

public class CourseTranslation
{
    public Guid CourseId { get; set; }
    public string LanguageCode { get; set; } = string.Empty;
    public string? Title { get; set; }
    public string? Description { get; set; }
    public string? Provider { get; set; }
    public string? Location { get; set; }
    public string? DurationText { get; set; }
    public string? Prerequisites { get; set; }
    public Course Course { get; set; } = null!;
}
