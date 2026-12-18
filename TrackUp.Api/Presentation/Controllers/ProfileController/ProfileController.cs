using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using TrackUp.Api_.Application.DTOS.Profile;
using TrackUp.Api_.Application.Interfaces.Profile;
using TrackUp.Api_.Infrastructure.Identity;

namespace TrackUp.Api_.Presentation.Controllers.ProfileController;

[ApiController]
[Route("api/profile")]
[Authorize]
[ServiceFilter(typeof(ActiveVerifiedUserFilter))]
public sealed class ProfileController(IProfileService profileService) : ControllerBase
{
    [Authorize]
    [ServiceFilter(typeof(ActiveVerifiedUserFilter))]
    [HttpGet("Me")]
    public async Task<IActionResult> Me(CancellationToken cancellationToken)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? User.FindFirstValue(System.IdentityModel.Tokens.Jwt.JwtRegisteredClaimNames.Sub);
        if (string.IsNullOrWhiteSpace(userId))
            return Unauthorized();

        var profile = await profileService.GetMyProfileAsync(userId, cancellationToken);
        return profile is null ? NotFound() : Ok(profile);
    }
    [HttpGet("/api/users/{userId}/profile")]
    [ProducesResponseType(typeof(OtherUserProfileResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetOtherUserProfile(
        [FromRoute] string userId,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(userId))
            return NotFound();

        var mediaBaseUrl = $"{Request.Scheme}://{Request.Host}{Request.PathBase}";
        var profile = await profileService.GetOtherUserProfileAsync(
            userId,
            mediaBaseUrl,
            cancellationToken);

        return profile is null ? NotFound() : Ok(profile);
    }

    [HttpGet("search")]
    [ProducesResponseType(typeof(IReadOnlyList<UserSearchResultResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> SearchUsers(
        [FromQuery] string? query,
        CancellationToken cancellationToken)
    {
        if (query?.Length > 100)
            return BadRequest(new { error = "Search query cannot exceed 100 characters." });

        var results = await profileService.SearchUsersAsync(query ?? string.Empty, cancellationToken);
        return Ok(results);
    }

    [HttpPut("me")]
    [ProducesResponseType(typeof(MyProfileResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> UpdateMyProfile(
        [FromBody] UpdateMyProfileRequest request,
        CancellationToken cancellationToken)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? User.FindFirstValue(System.IdentityModel.Tokens.Jwt.JwtRegisteredClaimNames.Sub);

        if (string.IsNullOrWhiteSpace(userId))
            return Unauthorized();

        var profile = await profileService.UpdateMyProfileAsync(userId, request, cancellationToken);
        return Ok(profile);
    }
}
