using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using TrackUp.Api_.Application.Interfaces.Connections;
using TrackUp.Api_.Application.DTOS.Connections;
using TrackUp.Api_.Infrastructure.Identity;

namespace TrackUp.Api_.Presentation.Controllers.Connections;

[ApiController]
[Route("api/connections")]
[Authorize]
[ServiceFilter(typeof(ActiveVerifiedUserFilter))]
public sealed class ConnectionsController(IConnectionService connectionService) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetMyConnections()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(userId))
            return Unauthorized();

        return Ok(await connectionService.GetMyConnectionsAsync(userId));
    }

    [HttpPost("{otherUserId}")]
    public async Task<IActionResult> SendRequest(string otherUserId)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(userId))
            return Unauthorized();

        try
        {
            return Ok(await connectionService.SendRequestAsync(userId, otherUserId));
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new { message = ex.Message });
        }
    }

    [HttpPatch("{connectionId:guid}/accept")]
    public Task<IActionResult> Accept(Guid connectionId, [FromQuery] Guid cycleId) => RespondAsync(
        () => connectionService.AcceptRequestAsync(GetCurrentUserId(), connectionId, cycleId));

    [HttpPatch("{connectionId:guid}/reject")]
    public Task<IActionResult> Reject(Guid connectionId, [FromQuery] Guid cycleId) => RespondAsync(
        () => connectionService.RejectRequestAsync(GetCurrentUserId(), connectionId, cycleId));

    [HttpDelete("{connectionId:guid}")]
    public Task<IActionResult> CancelOrDisconnect(Guid connectionId, [FromQuery] Guid cycleId, [FromQuery] string expectedStatus) => RespondAsync(
        () => connectionService.CancelOrDisconnectAsync(GetCurrentUserId(), connectionId, cycleId, expectedStatus));

    private string GetCurrentUserId() =>
        User.FindFirstValue(ClaimTypes.NameIdentifier)
        ?? throw new UnauthorizedAccessException("User is not authenticated.");

    private async Task<IActionResult> RespondAsync(Func<Task<ConnectionResponse>> action)
    {
        try
        {
            return Ok(await action());
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new { message = ex.Message });
        }
        catch (UnauthorizedAccessException)
        {
            return Unauthorized();
        }
    }
}
