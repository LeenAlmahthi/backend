namespace TrackUp.Api_.Application.DTOS.Courses
{ 
        public sealed class ITFieldDto
        {
            public Guid Id { get; init; }
            public string Code { get; init; } = "";
            public string NameEn { get; init; } = "";
            public string? NameAr { get; init; }
            public string? NameFr { get; init; }
        }
    
}
