using System.ComponentModel.DataAnnotations;

namespace TrackUp.Api_.Application.DTOS.Courses;

public sealed class CourseQuestionWriteDto
{
    [Required, StringLength(2000, MinimumLength = 1)] 
    public string Body { get; set; } = "";
}
