using TrackUp.Api_.Domain.Model;

namespace TrackUp.Api_.Domain.Model.Courses;

public class CourseAnswer
{
    public Guid Id { get; set; }
    public Guid QuestionId { get; set; }
    public string UserId { get; set; } = string.Empty;
    public string Body { get; set; } = string.Empty;
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
    public DateTimeOffset? RemovedAt { get; set; }
    public string? RemovedBy { get; set; }
    public string? RemovalReason { get; set; }
    public CourseQuestion Question { get; set; } = null!;
    public ApplicationUser User { get; set; } = null!;
    public ApplicationUser? RemovedByUser { get; set; }
}
