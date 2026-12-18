using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TrackUp.Api_.Application.DTOS.Courses;
using TrackUp.Api_.Application.Interfaces.Course;

namespace TrackUp.Api_.Presentation.Controllers.Courses;

[ApiController]
[Route("api/it-fields")]
public sealed class ITFieldsController(IITFieldService courses)
    : ControllerBase
{
    [AllowAnonymous]
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<ITFieldDto>>> Get(
        CancellationToken cancellationToken)
    {
        var fields = await courses.GetITFieldsAsync(cancellationToken);

        return Ok(fields);
    }

    [Authorize(Roles = "Admin")]
    [ServiceFilter(typeof(TrackUp.Api_.Infrastructure.Identity.AdminRoleFilter))]
    [HttpPost]
    public async Task<IActionResult> Create(
        ITFieldDto request,
        CancellationToken cancellationToken)
    {
        try
        {
            var id = await courses.CreateITFieldAsync(
                request,
                cancellationToken);

            return CreatedAtAction(
                nameof(Get),
                new { id },
                new { id });
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }
}