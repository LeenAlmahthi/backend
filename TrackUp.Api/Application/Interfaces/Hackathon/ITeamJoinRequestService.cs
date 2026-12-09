using TrackUp.Api_.Application.DTOS.Hackathon;

namespace TrackUp.Api_.Application.Interfaces.Hackathon;

public interface ITeamJoinRequestService
{
    Task SendRequestAsync(
        Guid teamId,
        CreateTeamJoinRequestDto request,
        string requesterId,
        CancellationToken cancellationToken = default);

    Task<bool> AcceptRequestAsync(
        Guid requestId,
        string ownerId,
        CancellationToken cancellationToken = default);

    Task<bool> RejectRequestAsync(
        Guid requestId,
        string ownerId,
        CancellationToken cancellationToken = default);

    Task<bool> CancelRequestAsync(
        Guid requestId,
        string requesterId,
        CancellationToken cancellationToken = default);
}
