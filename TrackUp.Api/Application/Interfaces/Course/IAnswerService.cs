using TrackUp.Api_.Application.DTOS.Courses;

namespace TrackUp.Api_.Application.Interfaces;

public interface IAnswerService
{
    Task<Guid?> CreateAnswerAsync(Guid questionId, string userId, CourseAnswerWriteDto request, CancellationToken cancellationToken = default);
    Task<bool> UpdateAnswerAsync(Guid id, string userId, CourseAnswerWriteDto request, CancellationToken cancellationToken = default);
    Task<bool> RemoveAnswerAsync(Guid id, string userId, bool isAdmin, string? reason = null, CancellationToken cancellationToken = default);
}
