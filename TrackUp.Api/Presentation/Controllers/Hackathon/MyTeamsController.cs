using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using TrackUp.Api_.Application.Interfaces.Hackathon;
using TrackUp.Api_.Infrastructure.Identity;

namespace TrackUp.Api_.Presentation.Controllers.Hackathon;

[ApiController]
[Route("api/me/teams")]
[Authorize]
[ServiceFilter(typeof(ActiveVerifiedUserFilter))]
public class MyTeamsController(ITeamsService teamsService) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Get([FromQuery] string languageCode = "en", CancellationToken cancellationToken = default)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue(System.IdentityModel.Tokens.Jwt.JwtRegisteredClaimNames.Sub);
        if (userId is null) return Unauthorized();
        return Ok(await teamsService.GetMyTeamsAsync(userId, languageCode, cancellationToken));
    }
}
