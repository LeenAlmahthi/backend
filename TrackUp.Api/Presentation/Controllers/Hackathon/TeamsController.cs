using Microsoft.AspNetCore.Authorization;
using TrackUp.Api_.Infrastructure.Identity;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using TrackUp.Api_.Application.DTOS.Hackathon;
using TrackUp.Api_.Application.Interfaces.Hackathon;

namespace TrackUp.Api_.Presentation.Controllers.Hackathon
{
    [ApiController]
    [Route("api/teams")]
    [Authorize]
    [ServiceFilter(typeof(ActiveVerifiedUserFilter))]
    public class TeamsController(
    ITeamJoinRequestService teamJoinRequestService
) : ControllerBase
    {

        [Authorize]
        [HttpPost("{teamId:guid}/requests")]
        public async Task<IActionResult> SendJoinRequestAsync(
            Guid teamId,
            [FromBody] CreateTeamJoinRequestDto request,
            CancellationToken cancellationToken)
        {
            var userId = UserId();

            if (userId is null)
                return Unauthorized();

            await teamJoinRequestService.SendRequestAsync(
                teamId,
                request,
                userId,
                cancellationToken);

            return NoContent();
        }
        [Authorize]
        [HttpPatch("requests/{requestId:guid}/accept")]
        public async Task<IActionResult> AcceptRequestAsync(
            Guid requestId,
            CancellationToken cancellationToken)
        {
            var userId = UserId();

            if (userId is null)
                return Unauthorized();

            var result = await teamJoinRequestService.AcceptRequestAsync(
                requestId,
                userId,
                cancellationToken);

            if (!result)
                return NotFound("Request not found.");

            return Ok(new { Message = "Request accepted successfully." });
        }

        [Authorize]
        [HttpPatch("requests/{requestId:guid}/reject")]
        public async Task<IActionResult> RejectRequestAsync(
            Guid requestId,
            CancellationToken cancellationToken)
        {
            var userId = UserId();

            if (userId is null)
                return Unauthorized();

            var result = await teamJoinRequestService.RejectRequestAsync(
                requestId,
                userId,
                cancellationToken);

            if (!result)
                return NotFound("Request not found.");

            return Ok(new { Message = "Request rejected successfully." });
        }

        [Authorize]
        [HttpDelete("requests/{requestId:guid}")]
        public async Task<IActionResult> CancelRequestAsync(
            Guid requestId,
            CancellationToken cancellationToken)
        {
            var userId = UserId();

            if (userId is null)
                return Unauthorized();

            var result = await teamJoinRequestService.CancelRequestAsync(
                requestId,
                userId,
                cancellationToken);

            if (!result)
                return NotFound("Request not found.");

            return Ok(new { Message = "Request cancelled successfully." });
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
