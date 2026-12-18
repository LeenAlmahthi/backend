using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TrackUp.Api_.Application.DTOS.Courses;
using TrackUp.Api_.Application.Interfaces;
using TrackUp.Api_.Infrastructure.Identity;

namespace TrackUp.Api_.Presentation.Controllers.Courses;

[ApiController]
[Route("api/courses")]
public sealed class CourseCatalogController(ICourseCatalogService courses, IQuestionService questions, IAnswerService answers) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<CoursePageDto>> Get([FromQuery] CourseCatalogQueryDto query, CancellationToken cancellationToken)
    {
        try { return Ok(await courses.GetCoursesAsync(query, cancellationToken: cancellationToken)); }
        catch (ArgumentException ex) { return BadRequest(new { error = ex.Message }); }
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<CourseCatalogItemDto>> GetById(Guid id, [FromQuery] string language = "en", CancellationToken cancellationToken = default)
    {
        var course = await courses.GetCourseAsync(id, language, cancellationToken: cancellationToken);
        return course is null ? NotFound() : Ok(course);
    }

    [HttpGet("{id:guid}/questions")]
    public async Task<IActionResult> GetQuestions(Guid id, CancellationToken cancellationToken)
    {
        var question = await questions.GetQuestionsAsync(id, cancellationToken);
        return question is null ? NotFound() : Ok(question);
    }

    [Authorize]
    [ServiceFilter(typeof(ActiveVerifiedUserFilter))]
    [HttpPost("{id:guid}/save")]
    public async Task<IActionResult> Save(Guid id, CancellationToken cancellationToken)
    {
        try { return await courses.SaveCourseAsync(id, CurrentUserId(), cancellationToken) ? NoContent() : NotFound(); }
        catch (UnauthorizedAccessException) { return Forbid(); }
    }

    [Authorize]
    [ServiceFilter(typeof(ActiveVerifiedUserFilter))]
    [HttpDelete("{id:guid}/save")]
    public async Task<IActionResult> Unsave(Guid id, CancellationToken cancellationToken) =>
        await courses.UnsaveCourseAsync(id, CurrentUserId(), cancellationToken) ? NoContent() : NotFound();

    [Authorize]
    [ServiceFilter(typeof(ActiveVerifiedUserFilter))]
    [HttpPost("{id:guid}/questions")]
    public async Task<IActionResult> CreateQuestion(Guid id, [FromBody] CourseQuestionWriteDto request, CancellationToken cancellationToken)
    {
        try
        {
            var newId = await questions.CreateQuestionAsync(id, CurrentUserId(), request, cancellationToken);
            return newId is null ? NotFound() : Created($"/api/courses/{id}/questions", new { id = newId });
        }
        catch (UnauthorizedAccessException) { return Forbid(); }
        catch (ArgumentException ex) { return BadRequest(new { error = ex.Message }); }
    }

    private string CurrentUserId() => User.FindFirstValue(ClaimTypes.NameIdentifier)
        ?? User.FindFirstValue(System.IdentityModel.Tokens.Jwt.JwtRegisteredClaimNames.Sub)
        ?? throw new UnauthorizedAccessException();
}
