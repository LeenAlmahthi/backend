using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TrackUp.Api_.Application.DTOS.Courses;
using TrackUp.Api_.Application.Interfaces;
using TrackUp.Api_.Infrastructure.Identity;

namespace TrackUp.Api_.Presentation.Controllers.Courses;

[ApiController]
[Route("api/course-questions")]
public sealed class CourseQuestionsController(IQuestionService courses) : ControllerBase
{
    [Authorize]
    [ServiceFilter(typeof(ActiveVerifiedUserFilter))]
    [HttpPut("{id:guid}")]
    public async Task<IActionResult> EditQuestion(
        Guid id,
        [FromBody] CourseQuestionWriteDto request,
        CancellationToken cancellationToken)
    {
        try
        {
            var isUpdated = await courses.UpdateQuestionAsync(
                id,
                UserId(),
                request,
                cancellationToken);

            if (!isUpdated)
            {
                return NotFound();
            }

            return NoContent();
        }
        catch (UnauthorizedAccessException)
        {
            return Forbid();
        }
        catch (ArgumentException exception)
        {
            return BadRequest(new { error = exception.Message });
        }
    }

    [Authorize]
    [ServiceFilter(typeof(ActiveVerifiedUserFilter))]
    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> DeleteQuestion(
        Guid id,
        [FromQuery] string? reason,
        CancellationToken cancellationToken)
    {
        try
        {
            var isDeleted = await courses.RemoveQuestionAsync(
                id,
                UserId(),
                User.IsInRole("Admin"),
                reason,
                cancellationToken);

            if (!isDeleted)
            {
                return NotFound();
            }

            return NoContent();
        }
        catch (ArgumentException exception)
        {
            return BadRequest(new { error = exception.Message });
        }
    }
    private string UserId()
    {
        return User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? User.FindFirstValue(
                System.IdentityModel.Tokens.Jwt.JwtRegisteredClaimNames.Sub)
            ?? throw new UnauthorizedAccessException();
    }
}