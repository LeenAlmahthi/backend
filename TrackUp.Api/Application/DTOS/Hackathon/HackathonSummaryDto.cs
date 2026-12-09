namespace TrackUp.Api_.Application.DTOS.Hackathon;

public class HackathonSummaryDto
{
    public int OpenCount { get; set; }
    public List<HackathonDeadlineDto> Deadlines { get; set; } = [];
}

public class HackathonDeadlineDto
{
    public Guid Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public DateTime RegistrationDeadline { get; set; }
}
