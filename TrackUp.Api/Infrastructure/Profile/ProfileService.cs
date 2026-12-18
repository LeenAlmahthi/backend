using Microsoft.EntityFrameworkCore;
using TrackUp.Api_.Application.Interfaces.Hackathon;
using TrackUp.Api_.Application.DTOS.Profile;
using TrackUp.Api_.Application.Interfaces.Course;
using TrackUp.Api_.Application.Interfaces.Profile;
using TrackUp.Api_.Common.Exceptions;
using TrackUp.Api_.Domain.Model;
using TrackUp.Api_.Domain.Model.Auth;
using TrackUp.Api_.Domain.Model.Courses;
using TrackUp.Api_.Domain.Model.Connections;
using TrackUp.Api_.Infrastructure.Data;

namespace TrackUp.Api_.Infrastructure.Profile;

public sealed class ProfileService(
    TrackUpDataContext db,
    IMediaStorage mediaStorage,
    ITeamsService teamsService,
    ILogger<ProfileService> logger) : IProfileService
{
    private const string PublicMediaPath = "/media/";

    public async Task<MyProfileResponse?> GetMyProfileAsync(
        string userId,
        CancellationToken cancellationToken = default)
    {
        var user = await db.Users
            .AsNoTracking()
            .Include(user => user.AvatarMedia)
            .Include(user => user.UserITFields)
                .ThenInclude(link => link.ITField)
            .SingleOrDefaultAsync(user => user.Id == userId, cancellationToken);

        return user is null ? null : MapProfile(user);
    }

    public async Task<OtherUserProfileResponse?> GetOtherUserProfileAsync(
        string userId,
        string mediaBaseUrl,
        CancellationToken cancellationToken = default)
    {
        var user = await db.Users
            .AsNoTracking()
            .Include(current => current.AvatarMedia)
            .Include(current => current.UserITFields)
                .ThenInclude(link => link.ITField)
            .SingleOrDefaultAsync(
                current => current.Id == userId && current.AccountStatus != "deleted",
                cancellationToken);

        if (user is null)
            return null;

        var normalizedBaseUrl = mediaBaseUrl.TrimEnd('/');
        var teams = await teamsService.GetMyTeamsAsync(userId, "en", cancellationToken);

        var peerIds = db.Connections.Where(c => c.Status == ConnectionStatuses.Accepted &&
                (c.UserLowId == userId || c.UserHighId == userId))
            .Select(c => c.UserLowId == userId ? c.UserHighId : c.UserLowId);
        var peers = await db.Users.AsNoTracking()
            .Where(u => peerIds.Contains(u.Id) && u.AccountStatus != "deleted")
            .OrderBy(u => u.FirstName).ThenBy(u => u.LastName).ThenBy(u => u.Id)
            .Select(u => new PublicConnectionSummary(u.Id, (u.FirstName + " " + u.LastName).Trim(),
                u.ProfessionalPosition, u.AvatarMedia == null ? null : "/media/" + u.AvatarMedia.StorageKey))
            .ToListAsync(cancellationToken);

        return new OtherUserProfileResponse
        {
            Id = user.Id,
            AccountStatus = user.AccountStatus,
            Teams = teams.Where(team => team.EventVisible).Select(team => new PublicProfileTeamResponse
            {
                Id = team.Id,
                TeamName = team.TeamName,
                HackathonId = team.HackathonId,
                HackathonTitle = team.HackathonTitle,
                Role = team.OwnerId == userId ? "Owner" : "Member",
                MemberCount = team.Members.Count,
                TeamSize = team.TeamSize,
                EventEligible = team.EventEligible
            }).ToList(),
            FirstName = user.FirstName,
            LastName = user.LastName,
            AvatarUrl = user.AvatarMedia is null
                ? null
                : $"{normalizedBaseUrl}{PublicMediaPath}{user.AvatarMedia.StorageKey}",
            Bio = user.Bio,
            ProfessionalPosition = user.ProfessionalPosition,
            ActiveRoadmapPosition = null,
            Connections = peers,
            ConnectionsCount = peers.Count,
            Links = new ProfileLinksResponse
            {
                LinkedIn = user.LinkedInUrl,
                GitHub = user.GitHubUrl,
                Portfolio = user.PortfolioUrl
            },
            ITFields = user.UserITFields
                .Where(link => link.ITField.IsActive)
                .OrderBy(link => link.ITField.NameEn)
                .Select(link => new ProfileITFieldResponse
                {
                    Id = link.ITFieldId,
                    Name = link.ITField.NameEn
                })
                .ToList()
        };
    }

    public async Task<IReadOnlyList<UserSearchResultResponse>> SearchUsersAsync(
        string query,
        CancellationToken cancellationToken = default)
    {
        var term = query.Trim();
        if (term.Length == 0)
        {
            return [];
        }

        var escapedTerm = term
            .Replace("\\", "\\\\", StringComparison.Ordinal)
            .Replace("%", "\\%", StringComparison.Ordinal)
            .Replace("_", "\\_", StringComparison.Ordinal);
        var pattern = $"%{escapedTerm}%";

        return await db.Users
            .AsNoTracking()
            .Where(user => user.AccountStatus != "deleted" &&
                (EF.Functions.ILike(user.FirstName, pattern, "\\") ||
                 EF.Functions.ILike(user.LastName, pattern, "\\") ||
                 EF.Functions.ILike(user.FirstName + " " + user.LastName, pattern, "\\")))
            .OrderBy(user => user.FirstName)
            .ThenBy(user => user.LastName)
            .ThenBy(user => user.Id)
            .Take(10)
            .Select(user => new UserSearchResultResponse
            {
                Id = user.Id,
                FirstName = user.FirstName,
                LastName = user.LastName,
                AvatarUrl = user.AvatarMedia == null
                    ? null
                    : "/media/" + user.AvatarMedia.StorageKey
            })
            .ToListAsync(cancellationToken);
    }

    public async Task<MyProfileResponse> UpdateMyProfileAsync(
        string userId,
        UpdateMyProfileRequest request,
        CancellationToken cancellationToken = default)
    {
        var firstName = request.FirstName.Trim();
        var lastName = request.LastName.Trim();

        if (firstName.Length == 0 || lastName.Length == 0)
            throw new ValidationException("First name and last name cannot be empty.");

        ValidateWebUrl(request.LinkedInUrl, nameof(request.LinkedInUrl));
        ValidateWebUrl(request.GitHubUrl, nameof(request.GitHubUrl));
        ValidateWebUrl(request.PortfolioUrl, nameof(request.PortfolioUrl));

        if (request.ITFieldIds is null || request.ITFieldIds.Count != request.ITFieldIds.Distinct().Count())
            throw new ValidationException("Duplicate IT field IDs are not allowed.");

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);

        // Serialize profile edits for the same user, including avatar replacement/removal.
        await db.Database.ExecuteSqlInterpolatedAsync($"SELECT pg_advisory_xact_lock(hashtextextended({userId}, 60))", cancellationToken);

        var user = await db.Users
            .Include(current => current.AvatarMedia)
            .Include(current => current.UserITFields)
            .SingleOrDefaultAsync(current => current.Id == userId, cancellationToken);

        if (user is null)
            throw new ValidationException("The user profile was not found.");

        var selectedFields = await db.ITFields
            .Where(field => request.ITFieldIds.Contains(field.Id) && field.IsActive)
            .ToListAsync(cancellationToken);

        if (selectedFields.Count != request.ITFieldIds.Count)
            throw new ValidationException("One or more selected IT fields are invalid or inactive.");

        var oldAvatar = user.AvatarMedia;
        MediaFile? newAvatar = null;

        if (request.AvatarMediaId.HasValue)
        {
            newAvatar = await db.MediaFiles.SingleOrDefaultAsync(
                media => media.Id == request.AvatarMediaId.Value
                    && media.Purpose == "avatar"
                    && media.UploadedBy == userId,
                cancellationToken);

            if (newAvatar is null)
                throw new ValidationException("The selected avatar is invalid or does not belong to this user.");
        }

        user.FirstName = firstName;
        user.LastName = lastName;
        user.Bio = NormalizeOptional(request.Bio);
        user.ProfessionalPosition = NormalizeOptional(request.ProfessionalPosition);
        user.LinkedInUrl = NormalizeOptional(request.LinkedInUrl);
        user.GitHubUrl = NormalizeOptional(request.GitHubUrl);
        user.PortfolioUrl = NormalizeOptional(request.PortfolioUrl);
        user.AvatarMediaId = newAvatar?.Id;

        var selectedFieldIds = selectedFields.Select(field => field.Id).ToHashSet();
        var linksToRemove = user.UserITFields
            .Where(link => !selectedFieldIds.Contains(link.ITFieldId))
            .ToList();
        db.UserITFields.RemoveRange(linksToRemove);

        var existingFieldIds = user.UserITFields
            .Select(link => link.ITFieldId)
            .ToHashSet();
        foreach (var field in selectedFields.Where(field => !existingFieldIds.Contains(field.Id)))
        {
            db.UserITFields.Add(new UserITField
            {
                UserId = userId,
                ITFieldId = field.Id
            });
        }

        await db.SaveChangesAsync(cancellationToken);
        var replacedAvatar = oldAvatar is not null && oldAvatar.Id != user.AvatarMediaId;
        if (replacedAvatar)
        {
            // Remove the old reference in the same transaction to avoid a concurrent reattachment.
            db.MediaFiles.Remove(oldAvatar!);
            await db.SaveChangesAsync(cancellationToken);
        }
        await transaction.CommitAsync(cancellationToken);

        if (replacedAvatar)
        {
            try
            {
                await mediaStorage.DeleteAsync(oldAvatar!.StorageKey, CancellationToken.None);
            }
            catch (Exception exception)
            {
                logger.LogWarning(exception, "Could not clean up old avatar {AvatarId}", oldAvatar!.Id);
            }
        }

        return (await GetMyProfileAsync(userId, cancellationToken))!;
    }

    private static MyProfileResponse MapProfile(ApplicationUser user) => new()
    {
        Id = user.Id,
        FirstName = user.FirstName,
        LastName = user.LastName,
        Email = user.Email ?? string.Empty,
        AvatarMediaId = user.AvatarMediaId,
        AvatarUrl = user.AvatarMedia is null
            ? null
            : $"{PublicMediaPath}{user.AvatarMedia.StorageKey}",
        Bio = user.Bio,
        ProfessionalPosition = user.ProfessionalPosition,
        Links = new ProfileLinksResponse
        {
            LinkedIn = user.LinkedInUrl,
            GitHub = user.GitHubUrl,
            Portfolio = user.PortfolioUrl
        },
        ITFields = user.UserITFields
            .Where(link => link.ITField.IsActive)
            .OrderBy(link => link.ITField.NameEn)
            .Select(link => new ProfileITFieldResponse
            {
                Id = link.ITFieldId,
                Name = link.ITField.NameEn
            })
            .ToList(),
        ConnectionsCount = null
    };

    private static string? NormalizeOptional(string? value)
    {
        var normalized = value?.Trim();
        return string.IsNullOrEmpty(normalized) ? null : normalized;
    }

    private static void ValidateWebUrl(string? value, string fieldName)
    {
        if (string.IsNullOrWhiteSpace(value))
            return;

        if (!Uri.TryCreate(value, UriKind.Absolute, out var uri)
            || (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
        {
            throw new ValidationException($"{fieldName} must be a valid HTTP or HTTPS URL.");
        }
    }
}
