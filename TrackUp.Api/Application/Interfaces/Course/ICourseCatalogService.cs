using TrackUp.Api_.Application.DTOS.Courses;

namespace TrackUp.Api_.Application.Interfaces;

public interface ICourseCatalogService
{
    Task<CoursePageDto> GetCoursesAsync(CourseCatalogQueryDto query, bool includeUnpublished = false, CancellationToken cancellationToken = default);
    Task<CourseCatalogItemDto?> GetCourseAsync(Guid id, string language = "en", bool includeUnpublished = false, CancellationToken cancellationToken = default);
    Task<bool> SaveCourseAsync(Guid courseId, string userId, CancellationToken cancellationToken = default);
    Task<bool> UnsaveCourseAsync(Guid courseId, string userId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<CourseCatalogItemDto>> GetSavedCoursesAsync(string userId, CancellationToken cancellationToken = default);
    //Task<IReadOnlyList<CourseQuestionDto>?> GetQuestionsAsync(Guid courseId, CancellationToken cancellationToken = default);
}
