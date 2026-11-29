using TrackUp.Api_.Application.DTOS.Courses;

namespace TrackUp.Api_.Application.Interfaces;

public interface ICourseManagementService
 {
    //Task<CoursePageDto> GetCoursesAsync(CourseCatalogQueryDto query, bool includeUnpublished = false, CancellationToken cancellationToken = default);
    Task<Guid> CreateCourseAsync(CourseWriteDto request, CancellationToken cancellationToken = default);
    Task<bool> UpdateCourseAsync(Guid id, CourseWriteDto request, CancellationToken cancellationToken = default);
    Task<bool> UnpublishCourseAsync(Guid id, CancellationToken cancellationToken = default);
}
