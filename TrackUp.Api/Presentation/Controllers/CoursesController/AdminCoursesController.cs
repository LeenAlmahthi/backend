using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TrackUp.Api_.Application.DTOS.Courses;
using TrackUp.Api_.Application.Interfaces;
using TrackUp.Api_.Infrastructure.Identity;

namespace TrackUp.Api_.Presentation.Controllers.Courses;

[ApiController]
//[Authorize(Roles = "Admin")]
//[ServiceFilter(typeof(ActiveVerifiedUserFilter))]
[Route("api/admin/courses")]
public sealed class AdminCoursesController(ICourseCatalogService courses , ICourseManagementService coursesManagement) : ControllerBase
{
    [HttpPost]
    //CancellationToken: To allow the service to detect when the HTTP request has been cancelled
    public async Task<IActionResult> Create(CourseWriteDto request, CancellationToken cancellationToken)
    {
        try 
        {
            var id = await coursesManagement.CreateCourseAsync(request, cancellationToken);
            return CreatedAtAction(nameof(GetById), new { id }, new { id }); 
        }
        catch (ArgumentException ex) 
        { 
            return BadRequest(new { error = ex.Message }); 
        }
    }

    [HttpPut("{id:guid}")]
    public async Task<IActionResult> Update(Guid id, CourseWriteDto request, CancellationToken cancellationToken)
    {
        try { 
            return await coursesManagement.UpdateCourseAsync(id, request, cancellationToken) ? NoContent() : NotFound(); }
        catch (ArgumentException ex) { return BadRequest(new { error = ex.Message }); }
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Unpublish(Guid id, CancellationToken cancellationToken) =>
        await coursesManagement.UnpublishCourseAsync(id, cancellationToken) ? NoContent() : NotFound();

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)
    {
        var course = await courses.GetCourseAsync(id, includeUnpublished: true, cancellationToken: cancellationToken);
        return course is null ? NotFound() : Ok(course);
    }
}
