using TrackUp.Api_.Application.DTOS.Hackathon;

namespace TrackUp.Api_.Application.Interfaces.Hackathon
{
    public interface IPublicHackathonService
    {
          Task<HackathonSummaryDto> GetSummaryAsync(string languageCode, CancellationToken cancellationToken = default);
        Task<HackathonQueryResponseDto> GetHackathonsAsync(HackathonQueryDto query, CancellationToken cancellationToken = default);
        Task<PublicHackathonResponseDto?> GetHackathonByIdAsync(Guid id, string languageCode , CancellationToken cancellationToken = default);
        Task<bool> SaveHackathonAsync(Guid hackathonId, string userId, CancellationToken cancellationToken = default);
        Task<bool> UnsaveHackathonAsync(Guid hackathonId, string userId, CancellationToken cancellationToken = default);

    }
}

