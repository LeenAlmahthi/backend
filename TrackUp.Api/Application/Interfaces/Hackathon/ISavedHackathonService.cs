using TrackUp.Api_.Application.DTOS.Hackathon;

namespace TrackUp.Api_.Application.Interfaces.Hackathon
{
    public interface ISavedHackathonService
    {
       
        Task<List<PublicHackathonResponseDto>> GetSavedHackathonsAsync(
            string userId,
            string languageCode = "en",
            CancellationToken cancellationToken = default);
    }
}
