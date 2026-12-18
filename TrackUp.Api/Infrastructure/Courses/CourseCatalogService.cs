using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using TrackUp.Api_.Application.DTOS.Courses;
using TrackUp.Api_.Application.Interfaces;
using TrackUp.Api_.Domain.Model;
using TrackUp.Api_.Infrastructure.Data;

namespace TrackUp.Api_.Infrastructure.Courses;

public sealed class CourseCatalogService(
    TrackUpDataContext db, UserManager<ApplicationUser> users) : ICourseCatalogService
{
    private const int PageSize = 10;

    public async Task<CoursePageDto> GetCoursesAsync(
        CourseCatalogQueryDto query,
        bool includeUnpublished = false,
        CancellationToken cancellationToken = default)
    {
        if (query.Page < 1 || query.Page > 1_000_000)
        {
            throw new ArgumentException(
                "Page must be between 1 and 1000000.");
        }

        var language = query.Language is "ar" or "fr"
            ? query.Language
            : "en";

        var courses = db.Courses
            .AsNoTracking()
            .Include(course => course.ITField)
            .Include(course => course.Translations)
            .Include(course => course.ImageMedia)
            .AsQueryable();

        if (!includeUnpublished)
        {
            courses = courses.Where(course => course.IsPublished);
        }

        if (query.CourseType?.Length > 0)
        {
            courses = courses.Where(
                course => query.CourseType.Contains(course.CourseType));
        }

        if (query.ITFieldId?.Length > 0)
        {
            courses = courses.Where(
                course => query.ITFieldId.Contains(course.ITFieldId));
        }

        if (query.Level?.Length > 0)
        {
            courses = courses.Where(
                course => course.Level != null &&
                         query.Level.Contains(course.Level));
        }

        if (query.IsFree.HasValue)
        {
            courses = courses.Where(
                course => course.IsFree == query.IsFree.Value);
        }

        if (query.DeliveryMethod?.Length > 0)
        {
            courses = courses.Where(
                course => query.DeliveryMethod.Contains(course.DeliveryMethod));
        }

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var term = query.Search.Trim();

            courses = courses.Where(course =>
                EF.Functions.ILike(
                    course.Translations
                        .Where(translation => translation.LanguageCode == language)
                        .Select(translation => translation.Title)
                        .FirstOrDefault() ?? course.TitleEn,
                    $"%{term}%") ||

                EF.Functions.ILike(
                    course.Translations
                        .Where(translation => translation.LanguageCode == language)
                        .Select(translation => translation.Provider)
                        .FirstOrDefault() ?? course.Provider,
                    $"%{term}%") ||

                EF.Functions.ILike(
                    course.Translations
                        .Where(translation => translation.LanguageCode == language)
                        .Select(translation => translation.Description)
                        .FirstOrDefault() ?? course.DescriptionEn,
                    $"%{term}%"));
        }

        var total = await courses.CountAsync(cancellationToken);

        courses = query.Sort.ToLowerInvariant() switch
        {
            "title" => courses
                .OrderBy(course =>
                    course.Translations
                        .Where(translation => translation.LanguageCode == language)
                        .Select(translation => translation.Title)
                        .FirstOrDefault() ?? course.TitleEn)
                .ThenBy(course => course.Id),

            "newest" or "" => courses
                .OrderByDescending(course => course.CreatedAt)
                .ThenBy(course => course.Id),

            _ => throw new ArgumentException(
                "Sort must be 'newest' or 'title'.")
        };

        var rows = await courses
            .Skip((query.Page - 1) * PageSize)
            .Take(PageSize)
            .ToListAsync(cancellationToken);

        var courseItems = rows
            .Select(course => CourseServiceHelpers.ToDto(course, language))
            .ToList();

        return new CoursePageDto(
            courseItems,
            query.Page,
            PageSize,
            total);
    }

    public async Task<CourseCatalogItemDto?> GetCourseAsync(
        Guid id,
        string language = "en",
        bool includeUnpublished = false,
        CancellationToken cancellationToken = default)
    {
        var course = await db.Courses
            .AsNoTracking()
            .Include(course => course.ITField)
            .Include(course => course.Translations)
            .Include(course => course.ImageMedia)
            .FirstOrDefaultAsync(
                course => course.Id == id &&
                         (includeUnpublished || course.IsPublished),
                cancellationToken);

        return course is null
            ? null
            : CourseServiceHelpers.ToDto(course, language);
    }

    public async Task<bool> SaveCourseAsync(
        Guid courseId,
        string userId,
        CancellationToken cancellationToken = default)
    {
        await CourseServiceHelpers.RequireEligibleUserAsync(users, userId);

        var courseExists = await db.Courses.AnyAsync(
            course => course.Id == courseId && course.IsPublished,
            cancellationToken);

        if (!courseExists)
        {
            return false;
        }

        await db.Database.ExecuteSqlInterpolatedAsync(
            $"INSERT INTO saved_courses (user_id, course_id, saved_at) VALUES ({userId}, {courseId}, {DateTimeOffset.UtcNow}) ON CONFLICT (user_id, course_id) DO NOTHING",
            cancellationToken);

        return true;
    }

    public async Task<bool> UnsaveCourseAsync(
        Guid courseId,
        string userId,
        CancellationToken cancellationToken = default)
    {
        var savedCourse = await db.SavedCourses.FindAsync(
            [userId, courseId],
            cancellationToken);

        if (savedCourse is null)
        {
            return false;
        }

        db.SavedCourses.Remove(savedCourse);

        await db.SaveChangesAsync(cancellationToken);

        return true;
    }

    public async Task<IReadOnlyList<CourseCatalogItemDto>> GetSavedCoursesAsync(
        string userId,
        CancellationToken cancellationToken = default)
    {
        var savedCourses = await db.SavedCourses
            .AsNoTracking()
            .Where(savedCourse => savedCourse.UserId == userId)
            .Include(savedCourse => savedCourse.Course)
                .ThenInclude(course => course.ITField)
            .Include(savedCourse => savedCourse.Course)
                .ThenInclude(course => course.Translations)
            .Include(savedCourse => savedCourse.Course)
                .ThenInclude(course => course.ImageMedia)
            .OrderByDescending(savedCourse => savedCourse.SavedAt)
            .ToListAsync(cancellationToken);

        return savedCourses
            .Select(savedCourse =>
                CourseServiceHelpers.ToDto(savedCourse.Course, "en"))
            .ToList();
    }
}