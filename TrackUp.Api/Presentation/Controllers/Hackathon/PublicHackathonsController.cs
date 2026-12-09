
using Microsoft.AspNetCore.Authorization;
using TrackUp.Api_.Infrastructure.Identity;
using Microsoft.AspNetCore.Mvc;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using TrackUp.Api_.Application.DTOS.Hackathon;
using TrackUp.Api_.Application.Interfaces.Hackathon;
using TrackUp.Api_.Infrastructure.Hackathon;

namespace TrackUp.Api_.Presentation.Controllers.Hackathon;

[ApiController]
[Route("api/[controller]")]
public class PublicHackathonsController(
    IPublicHackathonService publicHackathonService,
    ITeamsService teamsService
) : ControllerBase
{
    // GET: api/PublicHackathons
    [HttpGet]
    public async Task<IActionResult> GetHackathonsAsync(
        [FromQuery] HackathonQueryDto query,
        CancellationToken cancellationToken)
    {
        var result = await publicHackathonService.GetHackathonsAsync(
            query,
            cancellationToken);

        return Ok(result);
    }

    [HttpGet("summary")]
    public async Task<IActionResult> GetSummaryAsync(
        [FromQuery] string languageCode = "en",
        CancellationToken cancellationToken = default)
    {
        return Ok(await publicHackathonService.GetSummaryAsync(languageCode, cancellationToken));
    }

    // GET: api/PublicHackathons/{id}
    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetHackathonByIdAsync(
        Guid id,
        [FromQuery] string languageCode = "en",
        CancellationToken cancellationToken = default)
    {
        var hackathon = await publicHackathonService.GetHackathonByIdAsync(
            id,
            languageCode,
            cancellationToken);

        if (hackathon is null)
            return NotFound("Hackathon not found.");

        return Ok(hackathon);
    }

    // GET: api/PublicHackathons/{hackathonId}/teams
    [Authorize]
    [ServiceFilter(typeof(ActiveVerifiedUserFilter))]
    [HttpGet("{hackathonId:guid}/teams")]
    public async Task<IActionResult> GetTeamsAsync(
        Guid hackathonId,
        CancellationToken cancellationToken)
    {
        var userId = UserId();

        if (userId is null)
            return Unauthorized();

        var teams = await teamsService.GetTeamAsync(
            hackathonId,
            cancellationToken);

        if (teams is null)
            return NotFound("No teams found for this hackathon.");

        return Ok(teams);
    }

    // POST: api/PublicHackathons/teams
    [Authorize]
    [ServiceFilter(typeof(ActiveVerifiedUserFilter))]
    [HttpPost("teams")]
    public async Task<IActionResult> CreateTeamAsync(
        [FromBody] TeamsDtos request,
        CancellationToken cancellationToken)
    {
        var userId = UserId();

        if (userId is null)
            return Unauthorized();

        var teamId = await teamsService.CreateTeamAsync(
            request,
            userId,
            cancellationToken);

        if (teamId is null)
            return BadRequest("Failed to create team.");

        return Ok(new { TeamId = teamId });
    }

    [Authorize]
    [ServiceFilter(typeof(ActiveVerifiedUserFilter))]
    [HttpPut("teams/{teamId:guid}")]
    public async Task<IActionResult> EditTeamAsync(Guid teamId, [FromBody] TeamsDtos request, CancellationToken cancellationToken)
    {
        var userId = UserId();
        if (userId is null) return Unauthorized();
        if (!await teamsService.EditTeamAsync(teamId, request, userId, cancellationToken)) return NotFound("Team not found.");
        return NoContent();
    }

    // DELETE: api/PublicHackathons/teams/{teamId}
    [Authorize]
    [ServiceFilter(typeof(ActiveVerifiedUserFilter))]
    [HttpDelete("teams/{teamId:guid}")]
    public async Task<IActionResult> DeleteTeamAsync(
        Guid teamId,
        CancellationToken cancellationToken)
    {
        var userId = UserId();

        if (userId is null)
            return Unauthorized();

        var result = await teamsService.DeleteTeamAsync(
            teamId,
            userId,
            cancellationToken);

        if (!result)
            return BadRequest("Failed to delete team.");

        return Ok(new { Message = "Team deleted successfully." });
    }

    // POST: api/PublicHackathons/{hackathonId}/save
    [Authorize]
    [HttpPost("{hackathonId:guid}/save")]
    public async Task<IActionResult> SaveHackathonAsync(
        Guid hackathonId,
        CancellationToken cancellationToken)
    {
        var userId = UserId();

        if (userId is null)
            return Unauthorized();

        var result = await publicHackathonService.SaveHackathonAsync(
            hackathonId,
            userId,
            cancellationToken);

        if (!result)
            return BadRequest("Hackathon does not exist, is unavailable, or is already saved.");

        return Ok(new { Message = "Hackathon saved successfully." });
    }

    // DELETE: api/PublicHackathons/{hackathonId}/save
    [Authorize]
    [HttpDelete("{hackathonId:guid}/save")]
    public async Task<IActionResult> UnsaveHackathonAsync(
        Guid hackathonId,
        CancellationToken cancellationToken)    
    {
        var userId = UserId();

        if (userId is null)
            return Unauthorized();

        var result = await publicHackathonService.UnsaveHackathonAsync(
            hackathonId,
            userId,
            cancellationToken);

        if (!result)
            return NotFound("Saved hackathon not found.");

        return Ok(new { Message = "Hackathon removed from saved list." });
    }

  


    private string? UserId()
    {
        return User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? User.FindFirstValue(JwtRegisteredClaimNames.Sub);
    }
}
