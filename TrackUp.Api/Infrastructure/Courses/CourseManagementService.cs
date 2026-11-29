using Microsoft.EntityFrameworkCore;
using TrackUp.Api_.Application.DTOS.Courses;
using TrackUp.Api_.Application.Interfaces;
using TrackUp.Api_.Domain.Model.Courses;
using TrackUp.Api_.Infrastructure.Data;

namespace TrackUp.Api_.Infrastructure.Courses;

public sealed class CourseManagementService(
    TrackUpDataContext db) : ICourseManagementService
{
    public async Task<Guid> CreateCourseAsync(
        CourseWriteDto request,
        CancellationToken cancellationToken = default)
    {
        CourseServiceHelpers.ValidateWrite(request);

        var isITFieldAvailable = await db.ITFields.AnyAsync(
            field => field.Id == request.ITFieldId && field.IsActive,
            cancellationToken);

        if (!isITFieldAvailable)
        {
            throw new ArgumentException(
                "The selected IT field is unavailable.");
        }

        await CourseServiceHelpers.ValidateImageAsync(
            db,
            request.ImageId,
            cancellationToken);

        var now = DateTimeOffset.UtcNow;

        var course = new Course
        {
            Id = Guid.NewGuid(),
            CreatedAt = now,
            UpdatedAt = now,
            IsPublished = true
        };

        CourseServiceHelpers.CopyCourse(request, course);

        course.IsPublished = true;

        CourseServiceHelpers.ReplaceTranslations(request, course);

        db.Courses.Add(course);

        await db.SaveChangesAsync(cancellationToken);

        return course.Id;
    }

    public async Task<bool> UpdateCourseAsync(
        Guid id,
        CourseWriteDto request,
        CancellationToken cancellationToken = default)
    {
        CourseServiceHelpers.ValidateWrite(request);

        var isITFieldAvailable = await db.ITFields.AnyAsync(
            field => field.Id == request.ITFieldId && field.IsActive,
            cancellationToken);

        if (!isITFieldAvailable)
        {
            throw new ArgumentException(
                "The selected IT field is unavailable.");
        }

        await CourseServiceHelpers.ValidateImageAsync(
            db,
            request.ImageId,
            cancellationToken);

        var course = await db.Courses
            .Include(course => course.Translations)
            .FirstOrDefaultAsync(course => course.Id == id, cancellationToken);

        if (course is null)
        {
            return false;
        }

        CourseServiceHelpers.CopyCourse(request, course);

        course.UpdatedAt = DateTimeOffset.UtcNow;

        var oldTranslations = course.Translations.ToList();

        db.CourseTranslations.RemoveRange(oldTranslations);

        course.Translations.Clear();

        CourseServiceHelpers.ReplaceTranslations(request, course);

        await db.SaveChangesAsync(cancellationToken);

        return true;
    }

    public async Task<bool> UnpublishCourseAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        var course = await db.Courses.FirstOrDefaultAsync(
            course => course.Id == id,
            cancellationToken);

        if (course is null)
        {
            return false;
        }

        course.IsPublished = false;
        course.UpdatedAt = DateTimeOffset.UtcNow;

        await db.SaveChangesAsync(cancellationToken);

        return true;
    }
}