
using TrackUp.Api_.Infrastructure.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TrackUp.Api_.Application.DTOS.Hackathon;
using TrackUp.Api_.Application.Interfaces.Hackathon;

namespace TrackUp.Api_.Presentation.Controllers.Hackathon;

[ApiController]
[Route("api/admin/hackathons")]
[Authorize(Roles = "Admin")]
[ServiceFilter(typeof(ActiveVerifiedUserFilter))]
[ServiceFilter(typeof(AdminRoleFilter))]
public class AdminHackathonsController(
    IHackathonManagementService hackathonManagementService
) : ControllerBase
{

    [HttpPost]
    public async Task<IActionResult> CreateHackathon(
        CreateHackathonDto request,
        CancellationToken cancellationToken)
    {
        var hackathonId =
            await hackathonManagementService.CreateHackathonAsync(
                request, cancellationToken);
        return StatusCode(201, new { id = hackathonId });
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetHackathonById(
        Guid id,
        CancellationToken cancellationToken)
    {
        var hackathon =
            await hackathonManagementService.GetHackathonByIdAsync(
                id, cancellationToken);

        if (hackathon is null)
            return NotFound(new { message = "Hackathon not found." });

        return Ok(hackathon);
    }

    [HttpGet]
    public async Task<IActionResult> GetHackathons(
        CancellationToken cancellationToken)
    {
        var hackathons =
            await hackathonManagementService.GetHackathonsAsync(
                cancellationToken);

        return Ok(hackathons);
    }

    [HttpPatch("{id:guid}")]
    public async Task<IActionResult> UpdateHackathon(
        Guid id,
        UpdateHackathonDto request,
        CancellationToken cancellationToken)
    {
        var updatedHackathon =
            await hackathonManagementService.UpdateHackathonAsync(
                id, request, cancellationToken);

        if (updatedHackathon is null)
            return NotFound(new { message = "Hackathon not found." });

        return Ok(updatedHackathon);
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> DeleteHackathon(
        Guid id,
        CancellationToken cancellationToken)
    {
        var deleted =
            await hackathonManagementService.DeleteHackathonAsync(
                id, cancellationToken);

        if (!deleted)
            return NotFound(new { message = "Hackathon not found." });

        return NoContent();
    }

    [HttpPatch("{id:guid}/publish")]
    public async Task<IActionResult> PublishHackathon(
        Guid id,
        CancellationToken cancellationToken)
    {
        await hackathonManagementService.RepublishHackathonAsync(
            id, cancellationToken);

        return Ok(new { message = "Hackathon published successfully." });
    }

    [HttpPatch("{id:guid}/unpublish")]
    public async Task<IActionResult> UnpublishHackathon(
        Guid id, [FromBody] TrackUp.Api_.Application.DTOS.Admin.AdminReason confirmation,
        CancellationToken cancellationToken)
    {
        await hackathonManagementService.UnpublishHackathonAsync(
            id, cancellationToken);

        return Ok(new { message = "Hackathon unpublished successfully." });
    }

    [HttpPatch("{id:guid}/cancel")]
    public async Task<IActionResult> CancelHackathon(
        Guid id,
        CancelHackathonDto request,
        CancellationToken cancellationToken)
    {
        await hackathonManagementService.CancelHackathonAsync(
            id, request, cancellationToken);

        return Ok(new { message = "Hackathon cancelled successfully." });
    }
}
