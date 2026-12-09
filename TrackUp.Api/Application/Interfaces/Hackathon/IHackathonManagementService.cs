using TrackUp.Api_.Application.DTOS.Hackathon;

namespace TrackUp.Api_.Application.Interfaces.Hackathon
{
    public interface IHackathonManagementService
    {
        Task<Guid?> CreateHackathonAsync(CreateHackathonDto request, CancellationToken cancellationToken = default);
        Task<HackathonResponseDto?> GetHackathonByIdAsync(Guid id, CancellationToken cancellationToken = default);
        Task<List<HackathonResponseDto>?> GetHackathonsAsync(CancellationToken cancellationToken = default);
        Task<HackathonResponseDto?> UpdateHackathonAsync(Guid id, UpdateHackathonDto request, CancellationToken cancellationToken = default);
        Task<bool> DeleteHackathonAsync(Guid id, CancellationToken cancellationToken = default);
        Task<bool> UnpublishHackathonAsync(Guid id, CancellationToken cancellationToken = default);
        Task<bool> RepublishHackathonAsync(Guid id, CancellationToken cancellationToken = default);
        Task<bool> CancelHackathonAsync(Guid id, CancelHackathonDto request, CancellationToken cancellationToken = default);
        //public Task<Guid?> CreateHackathonAsync(CancellationToken cancellationToken = default);
        //public Task<HackathonResponseDto?> GetHackathonAsync(CancellationToken cancellationToken = default);
        //public Task<HackathonResponseDto?> UpdateHackathonAsync(CancellationToken cancellationToken = default);
        //public Task<bool?> DeleteHackathonAsync(Guid id, CancellationToken cancellationToken = default);
        //public Task<bool?> UnpublishHackathonAsync(Guid id, CancellationToken cancellationToken = default);
        //public Task<bool?> republishHackathonAsync(Guid id, CancellationToken cancellationToken = default);
        //public Task<bool?> CancelHackathonAsync(Guid id, CancellationToken cancellationToken = default);
    }
}
