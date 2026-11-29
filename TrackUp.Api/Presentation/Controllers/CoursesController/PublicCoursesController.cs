// using Microsoft.AspNetCore.Mvc;
// using TrackUp.Api_.Application.DTOS.Courses;
// using TrackUp.Api_.Application.Interfaces;
// using TrackUp.Api_.Infrastructure.Courses;

// namespace TrackUp.Api_.Presentation.Controllers.Courses;

// [ApiController]
// [ServiceFilter(typeof(ApiKeyFilter))]
// [Route("public-api/courses")]
// public sealed class PublicCoursesController(ICourseCatalogService courses, ICourseManagementService coursesAdmin) : ControllerBase
// {
//     [HttpGet]
//     public async Task<IActionResult> Get([FromQuery] CourseCatalogQueryDto query, CancellationToken cancellationToken)
//     {
//         var management = IsManagementKey();
//         try { return Ok(await courses.GetCoursesAsync(query, management, cancellationToken)); }
//         catch (ArgumentException ex) { return BadRequest(new { error = ex.Message }); }
//     }

//     [HttpGet("{id:guid}")]
//     public async Task<IActionResult> GetById(Guid id, [FromQuery] string language = "en", CancellationToken cancellationToken = default)
//     {
//         var course = await courses.GetCourseAsync(id, language, IsManagementKey(), cancellationToken);
//         return course is null ? NotFound() : Ok(course);
//     }

//     [HttpPost]
//     public async Task<IActionResult> Create(CourseWriteDto request, CancellationToken cancellationToken)
//     {
//         if (!IsManagementKey()) return Forbid();
//         try { var id = await coursesAdmin.CreateCourseAsync(request, cancellationToken); return Created($"/public-api/courses/{id}", new { id }); }
//         catch (ArgumentException ex) { return BadRequest(new { error = ex.Message }); }
//     }

//     [HttpPut("{id:guid}")]
//     public async Task<IActionResult> Update(Guid id, CourseWriteDto request, CancellationToken cancellationToken)
//     {
//         if (!IsManagementKey()) return Forbid();
//         try { return await coursesAdmin.UpdateCourseAsync(id, request, cancellationToken) ? NoContent() : NotFound(); }
//         catch (ArgumentException ex) { return BadRequest(new { error = ex.Message }); }
//     }

//     [HttpDelete("{id:guid}")]
//     public async Task<IActionResult> Unpublish(Guid id, CancellationToken cancellationToken)
//     {
//         if (!IsManagementKey()) return Forbid();
//         return await coursesAdmin.UnpublishCourseAsync(id, cancellationToken) ? NoContent() : NotFound();
//     }

//     private bool IsManagementKey() => HttpContext.Items["CourseApiKeyScope"] as string == "management";
// }
