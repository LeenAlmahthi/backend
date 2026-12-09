using TrackUp.Api_.Application.DTOS.Courses;
using TrackUp.Api_.Application.Interfaces.Course;
using TrackUp.Api_.Domain.Model.Courses;
using TrackUp.Api_.Infrastructure.Data;

namespace TrackUp.Api_.Infrastructure.Courses;

public sealed class MediaUploadService(
    TrackUpDataContext db,
    IMediaStorage storage) : IMediaUploadService
{
    private const int MaximumGeneralFileSizeBytes = 10 * 1024 * 1024;
    private const int MaximumAvatarFileSizeBytes = 2 * 1024 * 1024;

    private static readonly IReadOnlyDictionary<string, (string Extension, byte[] Signature)> SupportedTypes =
        new Dictionary<string, (string, byte[])>(StringComparer.OrdinalIgnoreCase)
        {
            ["image/jpeg"] = (".jpg", [0xFF, 0xD8, 0xFF]),
            ["image/png"] = (".png", [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A]),
            ["image/webp"] = (".webp", [0x52, 0x49, 0x46, 0x46])
        };

    private static readonly HashSet<string> SupportedPurposes =
        ["avatar", "course", "hackathon"];

    public async Task<MediaUploadDto> UploadAsync(
        Stream content,
        long sizeBytes,
        string mediaType,
        string purpose,
        string userId,
        CancellationToken cancellationToken = default)
    {
        if (content is null || !content.CanRead)
        {
            throw new ArgumentException("A readable image file is required.");
        }

        if (sizeBytes <= 0)
        {
            throw new ArgumentException("The image file cannot be empty.");
        }

        if (!SupportedPurposes.Contains(purpose))
        {
            throw new ArgumentException("Purpose must be avatar, course, or hackathon.");
        }

        var maximumFileSizeBytes = purpose == "avatar"
            ? MaximumAvatarFileSizeBytes
            : MaximumGeneralFileSizeBytes;

        if (sizeBytes > maximumFileSizeBytes)
        {
            var maximumSizeLabel = purpose == "avatar" ? "2 MiB" : "10 MB";
            throw new ArgumentException($"The {purpose} image cannot exceed {maximumSizeLabel}.");
        }

        if (!SupportedTypes.TryGetValue(mediaType, out var typeInfo))
        {
            throw new ArgumentException("Only JPEG, PNG, and WebP images are supported.");
        }

        if (!content.CanSeek)
        {
            throw new ArgumentException("The uploaded image stream must be seekable.");
        }

        var signature = new byte[typeInfo.Signature.Length];
        var bytesRead = await content.ReadAsync(signature, cancellationToken);
        var signatureMatches = bytesRead == typeInfo.Signature.Length &&
            signature.AsSpan().SequenceEqual(typeInfo.Signature);

        if (signatureMatches && mediaType.Equals("image/webp", StringComparison.OrdinalIgnoreCase))
        {
            content.Position = 8;
            var webpMarker = new byte[4];
            bytesRead = await content.ReadAsync(webpMarker, cancellationToken);
            signatureMatches = bytesRead == webpMarker.Length && webpMarker.AsSpan().SequenceEqual("WEBP"u8);
        }

        content.Position = 0;
        if (!signatureMatches)
        {
            throw new ArgumentException("The file content does not match the declared image type.");
        }

        var storageKey = await storage.SaveAsync(
            purpose,
            typeInfo.Extension,
            content,
            cancellationToken);

        try
        {
            var mediaFile = new MediaFile
            {
                Id = Guid.NewGuid(),
                StorageKey = storageKey,
                MediaType = mediaType.ToLowerInvariant(),
                SizeBytes = checked((int)sizeBytes),
                Purpose = purpose,
                UploadedBy = userId,
                CreatedAt = DateTimeOffset.UtcNow
            };

            db.MediaFiles.Add(mediaFile);
            await db.SaveChangesAsync(cancellationToken);

            return new MediaUploadDto
            {
                Id = mediaFile.Id,
                StorageKey = mediaFile.StorageKey,
                MediaType = mediaFile.MediaType,
                SizeBytes = mediaFile.SizeBytes,
                Purpose = mediaFile.Purpose,
                CreatedAt = mediaFile.CreatedAt,
                Url = $"/media/{mediaFile.StorageKey}"
            };
        }
        catch
        {
            await storage.DeleteAsync(storageKey, CancellationToken.None);
            throw;
        }
    }
}
