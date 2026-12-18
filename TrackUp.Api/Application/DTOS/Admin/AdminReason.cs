using System.ComponentModel.DataAnnotations;
namespace TrackUp.Api_.Application.DTOS.Admin;
public sealed class AdminReason
{
    [Required, MinLength(5), MaxLength(500)]
    public string Reason { get; init; } = "";
}
