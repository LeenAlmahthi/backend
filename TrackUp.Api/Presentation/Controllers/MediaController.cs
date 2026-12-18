using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TrackUp.Api_.Application.Interfaces.Course;
using TrackUp.Api_.Infrastructure.Identity;

namespace TrackUp.Api_.Presentation.Controllers;

[ApiController]
[Route("api/media")]
[Authorize]
[ServiceFilter(typeof(ActiveVerifiedUserFilter))]
public sealed class MediaController(IMediaUploadService mediaUploadService) : ControllerBase
{
    [HttpPost("upload")]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(10 * 1024 * 1024 + 64 * 1024)]
    [RequestFormLimits(MultipartBodyLengthLimit = 10 * 1024 * 1024 + 64 * 1024)]
    public async Task<IActionResult> Upload(
        IFormFile? file,
        string purpose,
        CancellationToken cancellationToken)
    {
        if (purpose is "course" or "hackathon" && !User.IsInRole("Admin"))
        {
            return Forbid();
        }

        if (file is null)
        {
            return BadRequest(new { error = "An image file is required." });
        }

        try
        {
            await using var content = file.OpenReadStream();
            var result = await mediaUploadService.UploadAsync(
                content,
                file.Length,
                file.ContentType,
                purpose,
                UserId(),
                cancellationToken);

            return Created(result.Url, result);
        }
        catch (ArgumentException exception)
        {
            return BadRequest(new { error = exception.Message });
        }
        catch (UnauthorizedAccessException)
        {
            return Forbid();
        }
    }

    private string UserId() =>
        User.FindFirstValue(ClaimTypes.NameIdentifier)
        ?? User.FindFirstValue(System.IdentityModel.Tokens.Jwt.JwtRegisteredClaimNames.Sub)
        ?? throw new UnauthorizedAccessException();
}
