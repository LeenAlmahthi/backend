namespace TrackUp.Api_.Application.DTOS.Courses;

public sealed class CourseCatalogItemDto
{
    public Guid Id { get; init; }
    public string Title { get; init; } = "";
    public string Description { get; init; } = "";
    public string Provider { get; init; } = "";
    public string CourseType { get; init; } = "";
    public Guid ITFieldId { get; init; }
    public string ITFieldName { get; init; } = "";
    public string DeliveryMethod { get; init; } = "";
    public string? Level { get; init; }
    public bool IsFree { get; init; }
    public decimal? Price { get; init; }
    public string? Currency { get; init; }
    public string ExternalUrl { get; init; } = "";
    public DateTimeOffset? StartsAt { get; init; }
    public DateTimeOffset? EndsAt { get; init; }
    public string? EventTimezone { get; init; }
    public string? Location { get; init; }
    public string? DurationText { get; init; }
    public string? Prerequisites { get; init; }
    public string? LogoUrl { get; init; }
    public string? ImageUrl { get; init; }
    public bool IsPublished { get; init; }
    public DateTimeOffset CreatedAt { get; init; }
}
