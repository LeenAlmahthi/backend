using System.ComponentModel.DataAnnotations;

namespace TrackUp.Api_.Application.DTOS.Courses;

public sealed class CourseQuestionWriteDto : IValidatableObject
{
    [Required, StringLength(2000, MinimumLength = 1)] 
    public string Body { get; set; } = "";

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (string.IsNullOrWhiteSpace(Body))
        {
            yield return new ValidationResult(
                "Question cannot be empty.",
                [nameof(Body)]);
        }
    }
}
