using Microsoft.AspNetCore.Mvc;
using TrackUp.Api_.Application.DTOS.Courses;
using ITFieldDto = TrackUp.Api_.Application.DTOS.Courses.ITFieldDto;

namespace TrackUp.Api_.Application.Interfaces.Course
{
    public interface IITFieldService
    {
        Task<IReadOnlyList<ITFieldDto>> GetITFieldsAsync(CancellationToken cancellationToken = default);
        Task<Guid> CreateITFieldAsync(ITFieldDto request,CancellationToken cancellationToken = default);
    }
}
