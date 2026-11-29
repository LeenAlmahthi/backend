using TrackUp.Api_.Domain.Model;

namespace TrackUp.Api_.Domain.Model.Courses;

public class SavedCourse
{
    // Identity user IDs are strings in this project, so this FK follows the existing store.
    public string UserId { get; set; } = string.Empty;
    public Guid CourseId { get; set; }
    public DateTimeOffset SavedAt { get; set; }
    public ApplicationUser User { get; set; } = null!;
    public Course Course { get; set; } = null!;
}
