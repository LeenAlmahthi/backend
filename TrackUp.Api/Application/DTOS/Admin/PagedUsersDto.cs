namespace TrackUp.Api_.Application.DTOS.Admin;

public class PagedUsersDto
{
    public List<AdminUserDto> Items { get; set; } = new();
    public int TotalCount { get; set; }
    public int Page { get; set; }
    public int PageSize { get; set; }
}