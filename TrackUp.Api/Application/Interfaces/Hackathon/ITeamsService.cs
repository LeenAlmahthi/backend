using TrackUp.Api_.Application.DTOS.Hackathon;
using TrackUp.Api_.Domain.Model.Hackathon;

namespace TrackUp.Api_.Application.Interfaces.Hackathon
{
    public interface ITeamsService
    {
        public Task<Guid?> CreateTeamAsync(TeamsDtos request, string ID, CancellationToken cancellationToken = default);
        public Task<List<TeamResponseDto>?> GetTeamAsync(Guid ID, CancellationToken cancellationToken = default);

        public Task<List<TeamResponseDto>> GetMyTeamsAsync(string userId, string languageCode = "en", CancellationToken cancellationToken = default);
        public Task<bool> EditTeamAsync(Guid teamId, TeamsDtos request, string userId, CancellationToken cancellationToken = default);

        public Task<bool> DeleteTeamAsync(Guid teamId, string userId, CancellationToken cancellationToken = default);
    }
}
