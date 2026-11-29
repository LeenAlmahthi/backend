using TrackUp.Api_.Application.DTOS.Courses;
using CourseQuestionDto = TrackUp.Api_.Application.DTOS.Courses.CourseQuestionDto;

namespace TrackUp.Api_.Application.Interfaces;

public interface IQuestionService
{
    Task<Guid?> CreateQuestionAsync(Guid courseId, string userId, CourseQuestionWriteDto request, CancellationToken cancellationToken = default);
    Task<bool> UpdateQuestionAsync(Guid id, string userId, CourseQuestionWriteDto request, CancellationToken cancellationToken = default);
    Task<bool> RemoveQuestionAsync(Guid id, string userId, bool isAdmin, string? reason = null, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<CourseQuestionDto>?> GetQuestionsAsync(Guid courseId, CancellationToken cancellationToken = default);

}
