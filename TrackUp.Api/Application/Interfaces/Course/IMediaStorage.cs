namespace TrackUp.Api_.Application.Interfaces.Course;

public interface IMediaStorage
{
    Task<string> SaveAsync(
        string purpose,
        string extension,
        Stream content,
        CancellationToken cancellationToken = default);

    Task DeleteAsync(
        string storageKey,
        CancellationToken cancellationToken = default);
}
