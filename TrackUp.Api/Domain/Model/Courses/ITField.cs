namespace TrackUp.Api_.Domain.Model.Courses;

public class ITField
{
    public Guid Id { get; set; }
    public string Code { get; set; } = string.Empty;
    public string NameEn { get; set; } = string.Empty;
    public string? NameAr { get; set; }
    public string? NameFr { get; set; }
    public bool IsActive { get; set; } = true;
    public ICollection<Course> Courses { get; set; } = new List<Course>();
}
