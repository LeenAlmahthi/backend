namespace TrackUp.Api_.Application.DTOS.Courses;

public sealed record ApiKeyCreatedDto(Guid Id, string Label, string Scope, string ApiKey);
