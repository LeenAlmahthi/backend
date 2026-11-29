using System.ComponentModel.DataAnnotations;

namespace TrackUp.Api_.Application.DTOS.Courses
{
    public sealed class CourseTranslationDto
    {
        [Required, RegularExpression("^(ar|fr)$")]
        public string LanguageCode { get; set; } = "";

        [StringLength(150)]
        public string? Title { get; set; }

        [StringLength(10000)]
        public string? Description { get; set; }

        [StringLength(150)]
        public string? Provider { get; set; }

        [StringLength(300)]
        public string? Location { get; set; }

        [StringLength(150)]
        public string? DurationText { get; set; }
        public string? Prerequisites { get; set; }
    }

}
