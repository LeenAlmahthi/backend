using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using TrackUp.Api_.Application.DTOS.Chat;
using TrackUp.Api_.Application.Interfaces.Chat;
using TrackUp.Api_.Infrastructure.Identity;

namespace TrackUp.Api_.Presentation.Controllers.Chat;

[Route("api/[controller]")]
[ApiController]
[Authorize]
[ServiceFilter(typeof(ActiveVerifiedUserFilter))]
public sealed class ConversationController(IConversationService conversationService) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetMyConversations()
    {
        var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(currentUserId))
            return Unauthorized();

        return Ok(await conversationService.GetMyConversationsAsync(currentUserId));
    }

    [HttpPost]
    public async Task<IActionResult> GetOrCreateConversation([FromBody] CreateConversationRequest request)
    {
        var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(currentUserId))
            return Unauthorized();

        try
        {
            var conversation = await conversationService.GetOrCreateConversationAsync(
                currentUserId,
                request.OtherUserId);
            return Ok(conversation);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new { message = ex.Message });
        }
    }
}
