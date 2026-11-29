using TrackUp.Api_.Application.Interfaces.Course;

namespace TrackUp.Api_.Infrastructure.Courses;

public sealed class LocalMediaStorage(IWebHostEnvironment environment) : IMediaStorage
{
    private const string MediaDirectory = "media";

    public async Task<string> SaveAsync(
        string purpose,
        string extension,
        Stream content,
        CancellationToken cancellationToken = default)
    {
        var storageKey = $"{purpose}/{Guid.NewGuid():N}{extension}";
        var destination = GetFullPath(storageKey);
        Directory.CreateDirectory(Path.GetDirectoryName(destination)!);

        try
        {
            await using var output = new FileStream(
                destination,
                FileMode.CreateNew,
                FileAccess.Write,
                FileShare.None,
                bufferSize: 81920,
                useAsync: true);

            await content.CopyToAsync(output, cancellationToken);
            return storageKey;
        }
        catch
        {
            if (File.Exists(destination))
            {
                File.Delete(destination);
            }

            throw;
        }
    }

    public Task DeleteAsync(
        string storageKey,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var path = GetFullPath(storageKey);
        if (File.Exists(path))
        {
            File.Delete(path);
        }

        return Task.CompletedTask;
    }

    private string GetFullPath(string storageKey)
    {
        var webRoot = environment.WebRootPath
            ?? Path.Combine(environment.ContentRootPath, "wwwroot");
        var mediaRoot = Path.GetFullPath(Path.Combine(webRoot, MediaDirectory));
        var fullPath = Path.GetFullPath(Path.Combine(mediaRoot, storageKey));

        if (!fullPath.StartsWith(mediaRoot + Path.DirectorySeparatorChar, StringComparison.Ordinal))
        {
            throw new ArgumentException("Invalid media storage key.", nameof(storageKey));
        }

        return fullPath;
    }
}
