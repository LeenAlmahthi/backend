using System.ComponentModel.DataAnnotations;

namespace TrackUp.Api_.Application.DTOS.Courses;

public sealed class CourseQuestionWriteDto
{
    [Required, StringLength(150, MinimumLength = 1)] 
    public string Title { get; set; } = "";
    [Required, StringLength(2000, MinimumLength = 1)] 
    public string Body { get; set; } = "";
}
