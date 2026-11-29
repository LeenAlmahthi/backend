namespace TrackUp.Api_.Application.DTOS.Courses;

public sealed class MediaUploadDto
{
    public Guid Id { get; init; }
    public string StorageKey { get; init; } = string.Empty;
    public string MediaType { get; init; } = string.Empty;
    public int SizeBytes { get; init; }
    public string Purpose { get; init; } = string.Empty;
    public DateTimeOffset CreatedAt { get; init; }
    public string Url { get; init; } = string.Empty;
}
