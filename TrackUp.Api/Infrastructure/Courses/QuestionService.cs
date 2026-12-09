using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using TrackUp.Api_.Application.DTOS.Courses;
using TrackUp.Api_.Application.Interfaces;
using TrackUp.Api_.Domain.Model;
using TrackUp.Api_.Infrastructure.Data;
using CourseAnswerDto = TrackUp.Api_.Application.DTOS.Courses.CourseAnswerDto;
using CourseQuestionDto = TrackUp.Api_.Application.DTOS.Courses.CourseQuestionDto;
using CourseQuestionModel = TrackUp.Api_.Domain.Model.Courses.CourseQuestion;

namespace TrackUp.Api_.Infrastructure.Courses;

public sealed class QuestionService(
    TrackUpDataContext db,
    UserManager<ApplicationUser> users) : IQuestionService
{
    public async Task<IReadOnlyList<CourseQuestionDto>?> GetQuestionsAsync(
        Guid courseId,
        CancellationToken cancellationToken = default)
    {
        var courseExists = await db.Courses.AnyAsync(
            course => course.Id == courseId && course.IsPublished,
            cancellationToken);

        if (!courseExists)
        {
            return null;
        }

        var questions = await db.CourseQuestions
            .AsNoTracking()
            .Where(question =>
                question.CourseId == courseId &&
                question.RemovedAt == null)
            .Include(question => question.User)
            .Include(question => question.Answers)
                .ThenInclude(answer => answer.User)
            .OrderByDescending(question => question.CreatedAt)
            .ToListAsync(cancellationToken);

        return questions
            .Select(question => new CourseQuestionDto
            {
                Id = question.Id,
                CourseId = question.CourseId,
                UserId = question.UserId,
                AuthorName = CourseServiceHelpers.AuthorName(question.User),
                Title = question.Title,
                Body = question.Body,
                CreatedAt = question.CreatedAt,
                UpdatedAt = question.UpdatedAt,

                Answers = question.Answers
                    .Where(answer => answer.RemovedAt == null)
                    .OrderBy(answer => answer.CreatedAt)
                    .Select(answer => new CourseAnswerDto
                    {
                        Id = answer.Id,
                        UserId = answer.UserId,
                        AuthorName = CourseServiceHelpers.AuthorName(answer.User),
                        Body = answer.Body,
                        CreatedAt = answer.CreatedAt,
                        UpdatedAt = answer.UpdatedAt
                    })
                    .ToList()
            })
            .ToList();
    }

    public async Task<Guid?> CreateQuestionAsync(
        Guid courseId,
        string userId,
        CourseQuestionWriteDto request,
        CancellationToken cancellationToken = default)
    {
        await CourseServiceHelpers.RequireEligibleUserAsync(
            users,
            userId);

        var courseExists = await db.Courses.AnyAsync(
            course => course.Id == courseId && course.IsPublished,
            cancellationToken);

        if (!courseExists)
        {
            return null;
        }

        var now = DateTimeOffset.UtcNow;

        var question = new CourseQuestionModel
        {
            Id = Guid.NewGuid(),
            CourseId = courseId,
            UserId = userId,
            Title = CourseServiceHelpers.Clean(request.Title),
            Body = CourseServiceHelpers.Clean(request.Body),
            CreatedAt = now,
            UpdatedAt = now
        };

        db.CourseQuestions.Add(question);

        await db.SaveChangesAsync(cancellationToken);

        return question.Id;
    }

    public async Task<bool> UpdateQuestionAsync(
        Guid id,
        string userId,
        CourseQuestionWriteDto request,
        CancellationToken cancellationToken = default)
    {
        await CourseServiceHelpers.RequireEligibleUserAsync(
            users,
            userId);

        var question = await db.CourseQuestions
            .Include(question => question.Course)
            .FirstOrDefaultAsync(
                question =>
                    question.Id == id &&
                    question.RemovedAt == null,
                cancellationToken);

        if (question is null ||
            question.UserId != userId ||
            !question.Course.IsPublished)
        {
            return false;
        }

        question.Title = CourseServiceHelpers.Clean(request.Title);
        question.Body = CourseServiceHelpers.Clean(request.Body);
        question.UpdatedAt = DateTimeOffset.UtcNow;

        await db.SaveChangesAsync(cancellationToken);

        return true;
    }

    public async Task<bool> RemoveQuestionAsync(
        Guid id,
        string userId,
        bool isAdmin,
        string? reason = null,
        CancellationToken cancellationToken = default)
    {
        if (!isAdmin)
        {
            var actor = await users.FindByIdAsync(userId);

            isAdmin = actor is not null &&
                      await users.IsInRoleAsync(actor, "Admin");
        }

        var question = await db.CourseQuestions
            .Include(question => question.Course)
            .Include(question => question.Answers)
            .FirstOrDefaultAsync(
                question =>
                    question.Id == id &&
                    question.RemovedAt == null,
                cancellationToken);

        if (question is null ||
            (!isAdmin && question.UserId != userId) ||
            (!isAdmin && !question.Course.IsPublished))
        {
            return false;
        }

        if (isAdmin && string.IsNullOrWhiteSpace(reason))
        {
            throw new ArgumentException(
                "A moderation reason is required.");
        }

        var now = DateTimeOffset.UtcNow;

        question.RemovedAt = now;
        question.RemovedBy = userId;
        question.RemovalReason = isAdmin
            ? CourseServiceHelpers.Clean(reason!)
            : null;

        foreach (var answer in question.Answers
                     .Where(answer => answer.RemovedAt == null))
        {
            answer.RemovedAt = now;
            answer.RemovedBy = userId;
            answer.RemovalReason = isAdmin
                ? CourseServiceHelpers.Clean(reason!)
                : null;
        }

        await db.SaveChangesAsync(cancellationToken);

        return true;
    }
}