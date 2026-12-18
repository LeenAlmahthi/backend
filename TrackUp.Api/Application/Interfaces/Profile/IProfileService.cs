using TrackUp.Api_.Application.DTOS.Profile;

namespace TrackUp.Api_.Application.Interfaces.Profile;

public interface IProfileService
{
    Task<MyProfileResponse?> GetMyProfileAsync(string userId, CancellationToken cancellationToken = default);
    Task<OtherUserProfileResponse?> GetOtherUserProfileAsync(string userId, string mediaBaseUrl, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<UserSearchResultResponse>> SearchUsersAsync(string query, CancellationToken cancellationToken = default);
    Task<MyProfileResponse> UpdateMyProfileAsync(string userId, UpdateMyProfileRequest request, CancellationToken cancellationToken = default);
}
