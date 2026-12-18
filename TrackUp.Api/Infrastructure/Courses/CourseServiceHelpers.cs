using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using TrackUp.Api_.Application.DTOS.Courses;
using TrackUp.Api_.Domain.Model;
using TrackUp.Api_.Domain.Model.Courses;
using TrackUp.Api_.Infrastructure.Data;
using CourseTranslationModel = TrackUp.Api_.Domain.Model.Courses.CourseTranslation;

namespace TrackUp.Api_.Infrastructure.Courses;

internal static class CourseServiceHelpers
{
    public static async Task RequireEligibleUserAsync(
        UserManager<ApplicationUser> users,
        string userId)
    {
        var user = await users.FindByIdAsync(userId);

        if (user is null ||
            !user.EmailConfirmed ||
            user.AccountStatus != "active")
        {
            throw new UnauthorizedAccessException(
                "An active, verified account is required.");
        }
    }

    public static async Task ValidateImageAsync(
        TrackUpDataContext db,
        Guid? imageId,
        CancellationToken cancellationToken)
    {
        if (imageId.HasValue &&
            !await db.MediaFiles.AnyAsync(
                mediaFile =>
                    mediaFile.Id == imageId &&
                    mediaFile.Purpose == "course",
                cancellationToken))
        {
            throw new ArgumentException(
                "The selected course image is unavailable.");
        }
    }

    public static string Clean(string text)
    {
        return text.Trim();
    }

    public static string CleanContribution(string? text, string name)
    {
        var value = text?.Trim();
        if (string.IsNullOrEmpty(value) || value.Length > 2000)
        {
            throw new ArgumentException(
                $"{name} must contain between 1 and 2000 characters.");
        }

        return value;
    }

    public static string AuthorName(ApplicationUser user)
    {
        return user.AccountStatus == "deleted"
            ? "Deleted user"
            : $"{user.FirstName} {user.LastName}".Trim();
    }

    public static void ValidateWrite(CourseWriteDto request)
    {
        static bool HttpUrl(string? value)
        {
            return Uri.TryCreate(
                       value,
                       UriKind.Absolute,
                       out var uri) &&
                   (uri.Scheme == Uri.UriSchemeHttp ||
                    uri.Scheme == Uri.UriSchemeHttps);
        }

        if (!HttpUrl(request.ExternalUrl))
        {
            throw new ArgumentException(
                "External URL must use http or https.");
        }

        if (request.IsFree && request.Price != 0)
        {
            throw new ArgumentException(
                "Free courses must have a price of zero.");
        }

        if (!request.IsFree && request.Price is <= 0)
        {
            throw new ArgumentException(
                "A known paid price must be greater than zero.");
        }

        if (!request.IsFree &&
            (request.Price is null) !=
            (request.Currency is null))
        {
            throw new ArgumentException(
                "Price and currency must be provided together for a paid course.");
        }

        if ((request.StartsAt is null) !=
                (request.EndsAt is null) ||
            (request.StartsAt.HasValue &&
             request.StartsAt >= request.EndsAt))
        {
            throw new ArgumentException(
                "Course dates must include a start before the end.");
        }

        if (request.StartsAt.HasValue &&
            string.IsNullOrWhiteSpace(request.EventTimezone))
        {
            throw new ArgumentException(
                "A timezone is required for scheduled courses.");
        }

        if (request.StartsAt.HasValue)
        {
            try
            {
                _ = TimeZoneInfo.FindSystemTimeZoneById(
                    request.EventTimezone!);
            }
            catch (TimeZoneNotFoundException)
            {
                throw new ArgumentException(
                    "Event timezone must be a valid IANA timezone.");
            }
            catch (InvalidTimeZoneException)
            {
                throw new ArgumentException(
                    "Event timezone must be a valid IANA timezone.");
            }
        }

        if (request.DeliveryMethod is "onsite" or "hybrid" &&
            string.IsNullOrWhiteSpace(request.Location))
        {
            throw new ArgumentException(
                "Location is required for onsite and hybrid courses.");
        }

        if (request.Translations
            .GroupBy(translation => translation.LanguageCode)
            .Any(group => group.Count() > 1))
        {
            throw new ArgumentException(
                "Each translation language can appear once.");
        }

        foreach (var translation in request.Translations)
        {
            if (translation.LanguageCode is not ("ar" or "fr"))
            {
                throw new ArgumentException(
                    "Translation language must be ar or fr.");
            }
        }
    }

    public static void CopyCourse(
        CourseWriteDto source,
        Course target)
    {
        target.TitleEn = Clean(source.TitleEn);
        target.DescriptionEn = Clean(source.DescriptionEn);
        target.Provider = Clean(source.Provider);

        target.CourseType = source.CourseType;
        target.ITFieldId = source.ITFieldId;
        target.DeliveryMethod = source.DeliveryMethod;

        target.Level = source.Level;
        target.IsFree = source.IsFree;
        target.Price = source.Price;
        target.Currency = source.Currency?.ToUpperInvariant();

        target.ExternalUrl = source.ExternalUrl;
        target.StartsAt = source.StartsAt;
        target.EndsAt = source.EndsAt;
        target.EventTimezone = source.EventTimezone;

        target.Location = source.Location;
        target.DurationText = source.DurationText;
        target.Prerequisites = source.Prerequisites;
        target.ImageId = source.ImageId;

        target.IsPublished = source.IsPublished;
    }

    public static void ReplaceTranslations(
        CourseWriteDto request,
        Course course)
    {
        foreach (var translation in request.Translations)
        {
            course.Translations.Add(
                new CourseTranslationModel
                {
                    CourseId = course.Id,
                    LanguageCode = translation.LanguageCode,
                    Title = translation.Title,
                    Description = translation.Description,
                    Provider = translation.Provider,
                    Location = translation.Location,
                    DurationText = translation.DurationText,
                    Prerequisites = translation.Prerequisites
                });
        }
    }

    public static CourseCatalogItemDto ToDto(
        Course course,
        string language)
    {
        var translation = course.Translations
            .FirstOrDefault(
                translation => translation.LanguageCode == language);

        return new CourseCatalogItemDto
        {
            Id = course.Id,

            Title = translation?.Title ?? course.TitleEn,
            Description = translation?.Description ?? course.DescriptionEn,
            Provider = translation?.Provider ?? course.Provider,

            CourseType = course.CourseType,
            ITFieldId = course.ITFieldId,

            ITFieldName = language switch
            {
                "ar" => course.ITField.NameAr ?? course.ITField.NameEn,
                "fr" => course.ITField.NameFr ?? course.ITField.NameEn,
                _ => course.ITField.NameEn
            },

            DeliveryMethod = course.DeliveryMethod,
            Level = course.Level,

            IsFree = course.IsFree,
            Price = course.Price,
            Currency = course.Currency,

            ExternalUrl = course.ExternalUrl,
            StartsAt = course.StartsAt,
            EndsAt = course.EndsAt,
            EventTimezone = course.EventTimezone,

            Location = translation?.Location ?? course.Location,
            DurationText = translation?.DurationText ?? course.DurationText,
            Prerequisites = translation?.Prerequisites ?? course.Prerequisites,
            LogoUrl = course.ImageMedia is null
                ? null
                : $"/media/{course.ImageMedia.StorageKey}",
            ImageUrl = course.ImageMedia is null
                ? null
                : $"/media/{course.ImageMedia.StorageKey}",

            IsPublished = course.IsPublished,
            CreatedAt = course.CreatedAt
        };
    }
}