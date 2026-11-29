namespace TrackUp.Api_.Application.DTOS.Courses;

public sealed record CoursePageDto(IReadOnlyList<CourseCatalogItemDto> Items, int Page, int PageSize, int TotalCount);
