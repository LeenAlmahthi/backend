using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TrackUp.Api_.Application.Interfaces;
using TrackUp.Api_.Infrastructure.Identity;

namespace TrackUp.Api_.Presentation.Controllers.Courses;

[ApiController]
[Authorize]
[ServiceFilter(typeof(ActiveVerifiedUserFilter))]
[Route("api/me/saved-courses")]
public sealed class SavedCoursesController(ICourseCatalogService courses) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Get(CancellationToken cancellationToken)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue(System.IdentityModel.Tokens.Jwt.JwtRegisteredClaimNames.Sub);
        if (userId is null) return Unauthorized();
        return Ok(await courses.GetSavedCoursesAsync(userId, cancellationToken));
    }
}
