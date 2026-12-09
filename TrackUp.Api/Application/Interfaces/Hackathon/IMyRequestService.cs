using TrackUp.Api_.Application.DTOS.Hackathon;

namespace TrackUp.Api_.Application.Interfaces.Hackathon
{
    public interface IMyRequestService
    {
        Task<MyTeamRequestsResponseDto> GetMyRequestsAsync(
            string userId,
            string languageCode = "en",
            CancellationToken cancellationToken = default);
    }
}