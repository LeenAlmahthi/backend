using TrackUp.Api_.Domain.Model;
using TrackUp.Api_.Domain.Model.Courses;

namespace TrackUp.Api_.Domain.Model.Auth;

public sealed class UserITField
{
    public string UserId { get; set; } = string.Empty;
    public ApplicationUser User { get; set; } = null!;

    public Guid ITFieldId { get; set; }
    public ITField ITField { get; set; } = null!;
}
