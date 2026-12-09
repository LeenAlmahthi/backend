namespace TrackUp.Api_.Application.DTOS.Hackathon
{
    public class MyTeamRequestsResponseDto
    {
        public List<TeamJoinRequestResponseDto> SentRequests { get; set; } = [];
        public List<TeamJoinRequestResponseDto> ReceivedRequests { get; set; } = [];
    }
}
