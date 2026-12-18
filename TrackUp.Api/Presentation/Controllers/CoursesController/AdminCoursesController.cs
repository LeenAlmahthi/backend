using Microsoft.EntityFrameworkCore;
using TrackUp.Api_.Infrastructure.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TrackUp.Api_.Application.DTOS.Courses;
using TrackUp.Api_.Application.Interfaces;
using TrackUp.Api_.Infrastructure.Identity;

namespace TrackUp.Api_.Presentation.Controllers.Courses;

[ApiController]
[Authorize(Roles = "Admin")]
[ServiceFilter(typeof(ActiveVerifiedUserFilter))]
[ServiceFilter(typeof(AdminRoleFilter))]
[Route("api/admin/courses")]
public sealed class AdminCoursesController(ICourseCatalogService courses , ICourseManagementService coursesManagement, TrackUpDataContext db) : ControllerBase
{
    // Editable base values and all translations. Never populate an edit form from a localized public DTO.
    [HttpGet]
    public async Task<IActionResult> List(CancellationToken ct) => Ok(await db.Courses.AsNoTracking()
        .OrderBy(c => c.TitleEn).ThenBy(c => c.Id)
        .Select(c => new { c.Id, c.TitleEn, c.DescriptionEn, c.Provider, c.CourseType, c.ITFieldId,
            c.DeliveryMethod, c.Level, c.IsFree, c.Price, c.Currency, c.ExternalUrl, c.StartsAt, c.EndsAt,
            c.EventTimezone, c.Location, c.DurationText, c.Prerequisites, c.ImageId,
            LogoUrl = c.ImageMedia == null ? null : "/media/" + c.ImageMedia.StorageKey,
            ImageUrl = c.ImageMedia == null ? null : "/media/" + c.ImageMedia.StorageKey,
            c.IsPublished,
            Translations = c.Translations.Select(t => new { t.LanguageCode, t.Title, t.Description,
                t.Provider, t.Location, t.DurationText, t.Prerequisites }) }).ToListAsync(ct));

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
    public async Task<IActionResult> Unpublish(Guid id, [FromBody] TrackUp.Api_.Application.DTOS.Admin.AdminReason confirmation, CancellationToken cancellationToken) =>
        await coursesManagement.UnpublishCourseAsync(id, cancellationToken) ? NoContent() : NotFound();

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)
    {
        var course = await courses.GetCourseAsync(id, includeUnpublished: true, cancellationToken: cancellationToken);
        return course is null ? NotFound() : Ok(course);
    }
}
