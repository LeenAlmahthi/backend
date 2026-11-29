using System.ComponentModel.DataAnnotations;

namespace TrackUp.Api_.Application.DTOS.Courses;

public sealed class CourseWriteDto
{
    [Required, StringLength(150, MinimumLength = 1)]
    public string TitleEn { get; set; } = "";
    [Required, StringLength(10000, MinimumLength = 1)]
    public string DescriptionEn { get; set; } = "";
    [Required, StringLength(150, MinimumLength = 1)]
    public string Provider { get; set; } = "";
    [Required, RegularExpression("^(course|workshop|bootcamp)$")]
    public string CourseType { get; set; } = "";
    [Required]
    public Guid ITFieldId { get; set; }
    [Required, RegularExpression("^(online|onsite|hybrid)$")]
    public string DeliveryMethod { get; set; } = "";
    [StringLength(20)]
    public string? Level { get; set; }

    public bool IsFree { get; set; }
    [Range(0, 9999999999)]
    public decimal? Price { get; set; }
    [StringLength(3, MinimumLength = 3)]
    public string? Currency { get; set; }
    [Required, Url, StringLength(2048)]
    public string ExternalUrl { get; set; } = "";

    public DateTimeOffset? StartsAt { get; set; }

    public DateTimeOffset? EndsAt { get; set; }
    [StringLength(100)]
    public string? EventTimezone { get; set; }
    [StringLength(300)]
    public string? Location { get; set; }
    [StringLength(150)]
    public string? DurationText { get; set; }

    public string? Prerequisites { get; set; }

    public Guid? ImageId { get; set; }

    public bool IsPublished { get; set; } = true;

    public List<CourseTranslationDto> Translations { get; set; } = [];
}
