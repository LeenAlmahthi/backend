using TrackUp.Api_.Infrastructure.Data;
using TrackUp.Api_.Infrastructure.Hackathon;
using TrackUp.Api_.Application.Interfaces.Course;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using TrackUp.Api_.Application.DTOS.Admin;
using TrackUp.Api_.Application.Interfaces.Admin;
using TrackUp.Api_.Domain.Model;

namespace TrackUp.Api_.Infrastructure.Admin;

public class AdminUserService : IAdminUserService
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly RoleManager<IdentityRole> _roleManager;

    private readonly TrackUpDataContext db;
    private readonly IMediaStorage storage;
    private readonly ILogger<AdminUserService> logger;

    public AdminUserService(TrackUpDataContext db, IMediaStorage storage, ILogger<AdminUserService> logger,
        UserManager<ApplicationUser> userManager,
        RoleManager<IdentityRole> roleManager)
    {
        this.db = db; this.storage = storage; this.logger = logger;
        _userManager = userManager;
        _roleManager = roleManager;
    }

    public async Task<PagedUsersDto> GetUsersAsync(
        int page,
        int pageSize,
        string? search,
        string? status)
    {
        page = Math.Max(page, 1);
        pageSize = Math.Clamp(pageSize, 1, 100);

        var query = _userManager.Users.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(search))
        {
            search = search.Trim().ToLowerInvariant();

            query = query.Where(user =>
                user.Email!.ToLower().Contains(search) ||
                (user.FirstName + " " + user.LastName).ToLower().Contains(search));
        }

        if (!string.IsNullOrWhiteSpace(status))
        {
            query = status switch {
                "unverified" => query.Where(user => user.AccountStatus == "active" && !user.EmailConfirmed),
                "verified" => query.Where(user => user.AccountStatus == "active" && user.EmailConfirmed),
                _ => query.Where(user => user.AccountStatus == status)
            };
        }

        var totalCount = await query.CountAsync();

        var users = await query
            .OrderBy(user => user.FirstName)
            .ThenBy(user => user.LastName).ThenBy(user => user.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        var items = new List<AdminUserDto>();

        foreach (var user in users)
        {
            items.Add(await MapUserAsync(user));
        }

        return new PagedUsersDto
        {
            Items = items,
            TotalCount = totalCount,
            Page = page,
            PageSize = pageSize
        };
    }

    public async Task<AdminUserDto?> GetUserByIdAsync(string id)
    {
        var user = await _userManager.FindByIdAsync(id);

        return user is null ? null : await MapUserAsync(user);
    }

    public async Task<bool> UpdateUserAsync(
        string id,
        UpdateUserRequest request)
    {
        await using var tx = await TeamRules.BeginAsync(db, default);
        var user = await _userManager.FindByIdAsync(id);

        if (user is null || user.AccountStatus == "deleted")
            return false;

        if (user.AccountStatus != request.AccountStatus)
        {
            if (string.IsNullOrWhiteSpace(request.Reason) || request.Reason.Trim().Length < 5)
                throw new InvalidOperationException("Enter a reason of at least five characters.");
            if (await _userManager.IsInRoleAsync(user, "Admin"))
                throw new InvalidOperationException("Remove the Admin role before changing account access.");
            if (request.AccountStatus == "suspended")
            {
                await RevokeAndCancelAsync(id);
            }
        }
        user.FirstName = request.FirstName.Trim();
        user.LastName = request.LastName.Trim();
        user.Bio = request.Bio;
        user.ProfessionalPosition = request.ProfessionalPosition;
        user.LinkedInUrl = request.LinkedInUrl;
        user.GitHubUrl = request.GitHubUrl;
        user.PortfolioUrl = request.PortfolioUrl;
        user.AccountStatus = request.AccountStatus;

        var result = await _userManager.UpdateAsync(user);
        if (!result.Succeeded) throw new InvalidOperationException(string.Join("; ", result.Errors.Select(e => e.Description)));
        await tx.CommitAsync();
        return true;
    }

    public async Task<bool> DeleteUserAsync(
        string id,
        string currentAdminId)
    {
        if (id == currentAdminId)
            throw new InvalidOperationException(
                "You cannot delete your own account.");

        await using var tx = await TeamRules.BeginAsync(db, default);
        var user = await _userManager.FindByIdAsync(id);

        if (user is null || user.AccountStatus == "deleted")
            return false;

        var roles = await _userManager.GetRolesAsync(user);

        if (roles.Contains("Admin"))
            throw new InvalidOperationException(
                "Remove the Admin role before deleting this account.");

        await RevokeAndCancelAsync(id);
        var owned = await db.Teams.Where(t => t.OwnerId == id).ToListAsync();
        foreach (var team in owned)
        {
            var next = await db.TeamMembers.Where(m => m.TeamId == team.Id && m.UserId != id &&
                m.User.AccountStatus == "active" && m.User.EmailConfirmed).OrderBy(m => m.JoinedAt)
                .ThenBy(m => m.UserId).Select(m => m.UserId).FirstOrDefaultAsync();
            if (next != null) team.OwnerId = next;
            // With no successor the historical team stays attached to the tombstone and hidden from recruitment.
        }
        var avatar = await db.MediaFiles.FirstOrDefaultAsync(m => m.Id == user.AvatarMediaId && m.Purpose == "avatar" && m.UploadedBy == id);
        await db.TeamMembers.Where(m => m.UserId == id).ExecuteDeleteAsync();
        await db.Connections.Where(c => c.UserLowId == id || c.UserHighId == id).ExecuteDeleteAsync();
        await db.SavedCourses.Where(c => c.UserId == id).ExecuteDeleteAsync();
        await db.SavedHackathons.Where(c => c.UserId == id).ExecuteDeleteAsync();
        await db.UserITFields.Where(c => c.UserId == id).ExecuteDeleteAsync();
        await db.UserLogins.Where(c => c.UserId == id).ExecuteDeleteAsync();
        await db.UserTokens.Where(c => c.UserId == id).ExecuteDeleteAsync();
        await db.UserRoles.Where(c => c.UserId == id).ExecuteDeleteAsync();
        user.AvatarMediaId = null; user.Email = null; user.EmailConfirmed = false;
        user.UserName = "deleted-" + Guid.NewGuid().ToString("N");
        user.FirstName = "Deleted"; user.LastName = "user"; user.Bio = user.ProfessionalPosition = null;
        user.LinkedInUrl = user.GitHubUrl = user.PortfolioUrl = null;
        user.PasswordHash = user.PhoneNumber = user.EmailConfirmationTokenHash = null;
        user.EmailConfirmationTokenExpiresAt = user.LastConfirmationEmailSentAt = null;
        user.AccountStatus = "deleted";

        user.NormalizedEmail = null; user.NormalizedUserName = user.UserName.ToUpperInvariant();
        user.SecurityStamp = Guid.NewGuid().ToString();
        if (avatar != null) db.MediaFiles.Remove(avatar);
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        if (avatar != null)
        {
            try { await storage.DeleteAsync(avatar.StorageKey); }
            catch (Exception e) { logger.LogWarning(e, "Unable to remove obsolete avatar media."); }
        }
        return true;
    }

    private async Task RevokeAndCancelAsync(string id)
    {
        await db.RefreshTokens.Where(t => t.UserId == id && t.RevokedAt == null)
            .ExecuteUpdateAsync(s => s.SetProperty(t => t.RevokedAt, DateTime.UtcNow));
        await db.TeamJoinRequests.Where(r => r.Status == "Pending" && (r.RequesterUserId == id || r.TeamOwnerId == id))
            .ExecuteUpdateAsync(s => s.SetProperty(r => r.Status, "Cancelled").SetProperty(r => r.RespondedAt, DateTime.UtcNow));
    }

    public async Task<IList<string>> GetAllRolesAsync()
    {
        return await _roleManager.Roles
            .Where(role => role.Name != null)
            .Select(role => role.Name!)
            .ToListAsync();
    }

    public async Task<IList<string>?> GetUserRolesAsync(string id)
    {
        var user = await _userManager.FindByIdAsync(id);

        if (user is null)
            return null;

        return await _userManager.GetRolesAsync(user);
    }

    public async Task<bool> UpdateUserRolesAsync(
        string id,
        UpdateUserRolesRequest request,
        string currentAdminId)
    {
        await using var tx = await TeamRules.BeginAsync(db, default);
        var user = await _userManager.FindByIdAsync(id);

        if (user is null || user.AccountStatus == "deleted")
            return false;

        var requestedRoles = request.Roles
            .Where(role => !string.IsNullOrWhiteSpace(role))
            .Select(role => role.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        if (!requestedRoles.Contains("User", StringComparer.OrdinalIgnoreCase) ||
            requestedRoles.Any(r => r != "User" && r != "Admin"))
            throw new InvalidOperationException("Choose User or User with Admin access.");
        if (requestedRoles.Contains("Admin") && (!user.EmailConfirmed || user.AccountStatus != "active"))
            throw new InvalidOperationException("Only active verified accounts can receive Admin access.");
        foreach (var role in requestedRoles)
        {
            if (!await _roleManager.RoleExistsAsync(role))
                throw new InvalidOperationException(
                    $"Role '{role}' does not exist.");
        }

        var currentRoles = await _userManager.GetRolesAsync(user);

        var isRemovingAdmin =
            currentRoles.Contains("Admin") &&
            !requestedRoles.Contains("Admin", StringComparer.OrdinalIgnoreCase);

        if (isRemovingAdmin)
        {
            if (id == currentAdminId)
                throw new InvalidOperationException(
                    "You cannot remove your own Admin role.");

            var adminCount = await _userManager.GetUsersInRoleAsync("Admin");

            if (adminCount.Count <= 1)
                throw new InvalidOperationException(
                    "You cannot remove the last Admin.");
        }

        var rolesToAdd = requestedRoles
            .Except(currentRoles, StringComparer.OrdinalIgnoreCase)
            .ToList();

        var rolesToRemove = currentRoles
            .Except(requestedRoles, StringComparer.OrdinalIgnoreCase)
            .ToList();

        if (rolesToAdd.Count > 0)
        {
            var addResult = await _userManager.AddToRolesAsync(user, rolesToAdd);

            if (!addResult.Succeeded)
                throw new InvalidOperationException(
                    string.Join("; ", addResult.Errors.Select(e => e.Description)));
        }

        if (rolesToRemove.Count > 0)
        {
            var removeResult = await _userManager.RemoveFromRolesAsync(
                user, rolesToRemove);

            if (!removeResult.Succeeded)
                throw new InvalidOperationException(
                    string.Join("; ", removeResult.Errors.Select(e => e.Description)));
        }

        await tx.CommitAsync();
        return true;
    }

    private async Task<AdminUserDto> MapUserAsync(ApplicationUser user)
    {
        return new AdminUserDto
        {
            Id = user.Id,
            Email = user.Email,
            FirstName = user.FirstName,
            LastName = user.LastName,
            Bio = user.Bio,
            ProfessionalPosition = user.ProfessionalPosition,
            LinkedInUrl = user.LinkedInUrl,
            GitHubUrl = user.GitHubUrl,
            PortfolioUrl = user.PortfolioUrl,
            AccountStatus = user.AccountStatus,
            EmailConfirmed = user.EmailConfirmed,
            Roles = await _userManager.GetRolesAsync(user)
        };
    }
}