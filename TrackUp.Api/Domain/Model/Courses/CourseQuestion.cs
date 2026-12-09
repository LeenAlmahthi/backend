using TrackUp.Api_.Domain.Model;

namespace TrackUp.Api_.Domain.Model.Courses;

public class CourseQuestion
{
    public Guid Id { get; set; }
    public Guid CourseId { get; set; }
    public string UserId { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Body { get; set; } = string.Empty;
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
    public DateTimeOffset? RemovedAt { get; set; }
    public string? RemovedBy { get; set; }
    public string? RemovalReason { get; set; }
    public Course Course { get; set; } = null!;
    public ApplicationUser User { get; set; } = null!;
    public ApplicationUser? RemovedByUser { get; set; }
    public ICollection<CourseAnswer> Answers { get; set; } = new List<CourseAnswer>();
}
