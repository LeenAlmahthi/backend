using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using TrackUp.Api_.Application.DTOS.Chat;
using TrackUp.Api_.Application.Interfaces.Chat;
using TrackUp.Api_.Infrastructure.Identity;

namespace TrackUp.Api_.Presentation.Controllers.Chat;

[Route("api/conversations/{conversationId:guid}/messages")]
[ApiController]
[Authorize]
[ServiceFilter(typeof(ActiveVerifiedUserFilter))]
public sealed class MessageController(IMessageService messageService) : ControllerBase
{
    [HttpPost("read/{throughId:guid}")]
    public async Task<IActionResult> MarkRead(Guid conversationId, Guid throughId)
    {
        var viewer = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(viewer)) return Unauthorized();
        await messageService.MarkReadAsync(conversationId, viewer, throughId);
        return NoContent();
    }

    [HttpGet]
    public async Task<IActionResult> GetConversationMessages(Guid conversationId)
    {
        var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(currentUserId))
            return Unauthorized();

        try
        {
            var messages = await messageService.GetConversationMessagesAsync(conversationId, currentUserId);
            return Ok(messages);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
    }

    [HttpPost]
    public async Task<IActionResult> SendMessage(
        Guid conversationId,
        [FromBody] SendMessageRequest request)
    {
        var senderId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(senderId))
            return Unauthorized();

        try
        {
            var message = await messageService.SendMessageAsync(
                conversationId,
                senderId,
                request.ClientMessageId,
                request.Content);

            return Ok(message);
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
