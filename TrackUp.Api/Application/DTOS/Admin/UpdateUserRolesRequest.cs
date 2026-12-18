using System.ComponentModel.DataAnnotations;

namespace TrackUp.Api_.Application.DTOS.Admin;

public class UpdateUserRolesRequest
{
    [Required]
    public List<string> Roles { get; set; } = new();
}