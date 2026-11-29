namespace TrackUp.Api_.Application.DTOS.Courses;

public sealed class CourseCatalogQueryDto
{
    public string? Search { get; set; }
    public string[]? CourseType { get; set; }
    public Guid[]? ITFieldId { get; set; }
    public string[]? Level { get; set; }
    public bool? IsFree { get; set; }
    public string[]? DeliveryMethod { get; set; }
    public string Sort { get; set; } = "newest";
    public int Page { get; set; } = 1;
    public string Language { get; set; } = "en";
}
