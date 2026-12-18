using TrackUp.Api_.Application.DTOS.Admin;

namespace TrackUp.Api_.Application.Interfaces.Admin;

public interface IAdminUserService
{
    Task<PagedUsersDto> GetUsersAsync(
        int page,
        int pageSize,
        string? search,
        string? status);

    Task<AdminUserDto?> GetUserByIdAsync(string id);

    Task<bool> UpdateUserAsync(string id, UpdateUserRequest request);

    Task<bool> DeleteUserAsync(string id, string currentAdminId);

    Task<IList<string>> GetAllRolesAsync();

    Task<IList<string>?> GetUserRolesAsync(string id);

    Task<bool> UpdateUserRolesAsync(
        string id,
        UpdateUserRolesRequest request,
        string currentAdminId);
}