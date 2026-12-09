using TrackUp.Api_.Application.DTOS.Connections;

namespace TrackUp.Api_.Application.Interfaces.Connections;

public interface IConnectionService
{
    Task<ConnectionResponse> SendRequestAsync(string currentUserId, string otherUserId);
    Task<List<ConnectionResponse>> GetMyConnectionsAsync(string currentUserId);
    Task<ConnectionResponse> AcceptRequestAsync(string currentUserId, Guid connectionId);
    Task<ConnectionResponse> RejectRequestAsync(string currentUserId, Guid connectionId);
    Task<ConnectionResponse> CancelOrDisconnectAsync(string currentUserId, Guid connectionId);
}
