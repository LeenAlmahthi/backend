using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity;
using TrackUp.Api_.Application.DTOS.Courses;
using TrackUp.Api_.Application.Interfaces;
using TrackUp.Api_.Domain.Model;
using TrackUp.Api_.Domain.Model.Courses;
using TrackUp.Api_.Infrastructure.Data;
using CourseAnswerModel = TrackUp.Api_.Domain.Model.Courses.CourseAnswer;

namespace TrackUp.Api_.Infrastructure.Courses;

public sealed class AnswerService(
    TrackUpDataContext db,
    UserManager<ApplicationUser> users) : IAnswerService
{
    public async Task<Guid?> CreateAnswerAsync(
        Guid questionId,
        string userId,
        CourseAnswerWriteDto request,
        CancellationToken cancellationToken = default)
    {
        await CourseServiceHelpers.RequireEligibleUserAsync(
            users,
            userId);

        var question = await db.CourseQuestions
            .Include(question => question.Course)
            .FirstOrDefaultAsync(
                question =>
                    question.Id == questionId &&
                    question.RemovedAt == null &&
                    question.Course.IsPublished,
                cancellationToken);

        if (question is null)
        {
            return null;
        }

        var now = DateTimeOffset.UtcNow;

        var answer = new CourseAnswerModel
        {
            Id = Guid.NewGuid(),
            QuestionId = questionId,
            UserId = userId,
            Body = CourseServiceHelpers.CleanContribution(request.Body, "Answer"),
            CreatedAt = now,
            UpdatedAt = now
        };

        db.CourseAnswers.Add(answer);

        await db.SaveChangesAsync(cancellationToken);

        return answer.Id;
    }

    public async Task<bool> UpdateAnswerAsync(
        Guid id,
        string userId,
        CourseAnswerWriteDto request,
        CancellationToken cancellationToken = default)
    {
        await CourseServiceHelpers.RequireEligibleUserAsync(
            users,
            userId);

        var answer = await db.CourseAnswers
            .Include(answer => answer.Question)
                .ThenInclude(question => question.Course)
            .FirstOrDefaultAsync(
                answer =>
                    answer.Id == id &&
                    answer.RemovedAt == null,
                cancellationToken);

        if (answer is null ||
            answer.UserId != userId ||
            answer.Question.RemovedAt != null ||
            !answer.Question.Course.IsPublished)
        {
            return false;
        }

        answer.Body = CourseServiceHelpers.CleanContribution(request.Body, "Answer");
        answer.UpdatedAt = DateTimeOffset.UtcNow;

        await db.SaveChangesAsync(cancellationToken);

        return true;
    }

    public async Task<bool> RemoveAnswerAsync(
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

        var answer = await db.CourseAnswers
            .Include(answer => answer.Question)
                .ThenInclude(question => question.Course)
            .FirstOrDefaultAsync(
                answer =>
                    answer.Id == id &&
                    answer.RemovedAt == null,
                cancellationToken);

        if (answer is null ||
            (!isAdmin && answer.UserId != userId) ||
            (!isAdmin && !answer.Question.Course.IsPublished))
        {
            return false;
        }

        if (isAdmin && string.IsNullOrWhiteSpace(reason))
        {
            throw new ArgumentException(
                "A moderation reason is required.");
        }

        answer.RemovedAt = DateTimeOffset.UtcNow;
        answer.RemovedBy = userId;
        answer.RemovalReason = isAdmin
            ? CourseServiceHelpers.Clean(reason!)
            : null;

        await db.SaveChangesAsync(cancellationToken);

        return true;
    }
}