using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.TagHelpers;
using System.Security.Claims;
using TrackUp.Api_.Application.DTOS.Hackathon;
using TrackUp.Api_.Application.Interfaces.Hackathon;

namespace TrackUp.Api_.Presentation.Controllers.Hackathon
{
    [ApiController]
    [Route("api/me/saved-Hackathons")]
    public class  SavedHackathonsController(ISavedHackathonService savedHackathonService) : ControllerBase
    {  // GET: api/PublicHackathons/saved?languageCode=en
        [Authorize]
        [HttpGet]
     
        public async Task<IActionResult> GetSavedHackathonsAsync(
            [FromQuery] string languageCode = "en",
            CancellationToken cancellationToken = default)
        {
            var userId = UserId();

            if (userId is null)
                return Unauthorized();

            var hackathons = await savedHackathonService.GetSavedHackathonsAsync(
                userId,
                languageCode,
                cancellationToken);

            return Ok(hackathons);
        }
        private string? UserId()
        {
            return User.FindFirstValue(ClaimTypes.NameIdentifier)
                ?? User.FindFirstValue(
                    System.IdentityModel.Tokens.Jwt.JwtRegisteredClaimNames.Sub)
                ?? null;
        }
    }
}
