using Microsoft.EntityFrameworkCore;
using TrackUp.Api_.Infrastructure.Data;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using TrackUp.Api_.Infrastructure.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TrackUp.Api_.Application.DTOS.Admin;
using TrackUp.Api_.Application.Interfaces.Admin;

namespace TrackUp.Api_.Presentation.Controllers.Admin;

[ApiController]
[Route("api/admin")]
[Authorize(Roles = "Admin")]
[ServiceFilter(typeof(ActiveVerifiedUserFilter))]
[ServiceFilter(typeof(AdminRoleFilter))]
public class AdminController : ControllerBase
{
    private readonly IAdminUserService _adminUserService;

    public AdminController(IAdminUserService adminUserService)
    {
        _adminUserService = adminUserService;
    }

    private string? CurrentAdminId =>
        User.FindFirstValue(ClaimTypes.NameIdentifier) ??
        User.FindFirstValue(JwtRegisteredClaimNames.Sub);

    [HttpGet("overview")]
    public async Task<IActionResult> Overview([FromServices] TrackUpDataContext db, CancellationToken ct)
    {
        var accounts = await db.Users.GroupBy(u => u.AccountStatus == "active"
                && !u.EmailConfirmed ? "unverified" : u.AccountStatus)
            .Select(g => new { Status = g.Key, Count = g.Count() })
            .ToDictionaryAsync(g => g.Status, g => g.Count, ct);
        var now = DateTime.UtcNow;
        var open = db.Hackathons.Where(h => h.IsPublished && !h.IsCancelled &&
            h.RegistrationStatus.ToLower() == "open" && h.RegistrationDeadline > now && h.EndDate > now);
        return Ok(new {
            accounts, totalUsers = accounts.Values.Sum(),
            publishedCourses = await db.Courses.CountAsync(c => c.IsPublished, ct),
            openEvents = await open.CountAsync(ct),
            deadlines = await open.OrderBy(h => h.RegistrationDeadline).ThenBy(h => h.Id).Take(4)
                .Select(h => new { h.Id, h.RegistrationDeadline, Title = h.Translations
                    .Where(t => t.LanguageCode == "en").Select(t => t.Title).FirstOrDefault() }).ToListAsync(ct)
        });
    }

    // GET: api/admin/users
    [HttpGet("users")]
    public async Task<IActionResult> GetUsers(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        [FromQuery] string? search = null,
        [FromQuery] string? status = null)
    {
        var result = await _adminUserService.GetUsersAsync(
            page, pageSize, search, status);

        return Ok(result);
    }

    // GET: api/admin/users/{id}
    [HttpGet("users/{id}")]
    public async Task<IActionResult> GetUser(string id)
    {
        var user = await _adminUserService.GetUserByIdAsync(id);

        return user is null ? NotFound() : Ok(user);
    }

    // PUT: api/admin/users/{id}
    [HttpPut("users/{id}")]
    public async Task<IActionResult> UpdateUser(
        string id,
        UpdateUserRequest request)
    {
        try
        {
            var updated = await _adminUserService.UpdateUserAsync(id, request);

            return updated ? NoContent() : NotFound();
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    // DELETE: api/admin/users/{id}
    [HttpDelete("users/{id}")]
    public async Task<IActionResult> DeleteUser(string id, [FromBody] AdminReason confirmation)
    {
        if (CurrentAdminId is null)
            return Unauthorized();

        try
        {
            var deleted = await _adminUserService.DeleteUserAsync(
                id, CurrentAdminId);

            return deleted ? NoContent() : NotFound();
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    // GET: api/admin/roles
    [HttpGet("roles")]
    public async Task<IActionResult> GetRoles()
    {
        return Ok(await _adminUserService.GetAllRolesAsync());
    }

    // GET: api/admin/users/{id}/roles
    [HttpGet("users/{id}/roles")]
    public async Task<IActionResult> GetUserRoles(string id)
    {
        var roles = await _adminUserService.GetUserRolesAsync(id);

        return roles is null ? NotFound() : Ok(roles);
    }

    // PUT: api/admin/users/{id}/roles
    [HttpPut("users/{id}/roles")]
    public async Task<IActionResult> UpdateUserRoles(
        string id,
        UpdateUserRolesRequest request)
    {
        if (CurrentAdminId is null)
            return Unauthorized();

        try
        {
            var updated = await _adminUserService.UpdateUserRolesAsync(
                id, request, CurrentAdminId);

            return updated ? NoContent() : NotFound();
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }
}