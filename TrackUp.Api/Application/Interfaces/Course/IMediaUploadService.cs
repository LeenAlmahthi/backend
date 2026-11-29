using TrackUp.Api_.Application.DTOS.Courses;

namespace TrackUp.Api_.Application.Interfaces.Course;

public interface IMediaUploadService
{
    Task<MediaUploadDto> UploadAsync(
        Stream content,
        long sizeBytes,
        string mediaType,
        string purpose,
        string userId,
        CancellationToken cancellationToken = default);
}
