namespace TrackUp.Api_.Application.DTOS.Courses;

public sealed class CourseAnswerDto
{
    public Guid Id { get; init; }
    public string UserId { get; init; } = "";
    public string AuthorName { get; init; } = "";
    public string Body { get; init; } = "";
    public DateTimeOffset CreatedAt { get; init; }
    public DateTimeOffset UpdatedAt { get; init; }
    public bool IsEdited => UpdatedAt > CreatedAt;
}
