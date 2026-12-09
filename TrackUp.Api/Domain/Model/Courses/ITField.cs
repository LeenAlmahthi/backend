using TrackUp.Api_.Domain.Model.Auth;

namespace TrackUp.Api_.Domain.Model.Courses;

public class ITField
{
    public Guid Id { get; set; }
    public string Code { get; set; } = string.Empty;
    public string NameEn { get; set; } = string.Empty;
    public string? NameAr { get; set; }
    public string? NameFr { get; set; }
    public bool IsActive { get; set; } = true;
    public ICollection<Hackathons> Hackathons { get; set; } = new List<Hackathons>();
    public ICollection<Course> Courses { get; set; } = new List<Course>();
    public ICollection<UserITField> UserITFields { get; set; } = new List<UserITField>();
}
