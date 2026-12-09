
using Microsoft.AspNetCore.Authorization;
using TrackUp.Api_.Infrastructure.Identity;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using TrackUp.Api_.Application.DTOS.Hackathon;
using TrackUp.Api_.Application.Interfaces.Hackathon;
using TrackUp.Api_.Infrastructure.Hackathon;

namespace TrackUp.Api_.Presentation.Controllers.Hackathon;

[ApiController]
[Route("api/me/my-requests")]
//[Authorize(Roles = "Admin")]
[Authorize]
[ServiceFilter(typeof(ActiveVerifiedUserFilter))]
public class MyRequestsController(
    IMyRequestService myRequestService
) : ControllerBase
{
    [Authorize]
    [HttpGet]
    public async Task<IActionResult> GetMyRequestsAsync(
        [FromQuery] string languageCode = "en",
        CancellationToken cancellationToken = default)
    {
        var userId = UserId();

        if (userId is null)
            return Unauthorized();

        var result = await myRequestService.GetMyRequestsAsync(
            userId,
            languageCode,
            cancellationToken);

        return Ok(result);
    }
    private string? UserId()
    {
        return User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? User.FindFirstValue(
                System.IdentityModel.Tokens.Jwt.JwtRegisteredClaimNames.Sub)
            ?? null;
    }
}
