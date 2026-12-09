using System.ComponentModel.DataAnnotations;

namespace TrackUp.Api_.Application.DTOS.Hackathon
{
    public class CancelHackathonDto
    {
        [Required]
        [MinLength(5)]
        public string Reason { get; set; } = string.Empty;
    }
}
