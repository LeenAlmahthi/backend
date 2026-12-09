using TrackUp.Api_.Domain.Model;

namespace TrackUp.Api_.Domain.Model.Courses;

public class MediaFile
{
    public Guid Id { get; set; }
    public string StorageKey { get; set; } = string.Empty;
    public string MediaType { get; set; } = string.Empty;
    public int SizeBytes { get; set; }
    public string Purpose { get; set; } = string.Empty;
    public string? UploadedBy { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public ApplicationUser? Uploader { get; set; }
    public ICollection<Course> Courses { get; set; } = new List<Course>();
    public ICollection<ApplicationUser> AvatarUsers { get; set; } = new List<ApplicationUser>();
}
