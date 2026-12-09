namespace TrackUp.Api_.Application.DTOS.Hackathon
{
    public class HackathonQueryDto
    {
        public string? Search { get; set; }

        public string? DeliveryMethod { get; set; }

        public string? Location { get; set; }

        public DateTime? From { get; set; }

        public DateTime? To { get; set; }

        public Guid? ITFieldId { get; set; }

        // upcoming or past
        public string? Period { get; set; }

        // start or newest
        public string? SortBy { get; set; } = "start";

        public int PageNumber { get; set; } = 1;

        public int PageSize { get; set; } = 10;
        public string LanguageCode { get; set; } = "en";
    }
}
