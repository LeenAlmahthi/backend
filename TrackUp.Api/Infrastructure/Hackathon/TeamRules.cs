using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using TrackUp.Api_.Application.DTOS.Hackathon;
using TrackUp.Api_.Common.Exceptions;
using TrackUp.Api_.Domain.Model;
using TrackUp.Api_.Infrastructure.Data;

namespace TrackUp.Api_.Infrastructure.Hackathon;

internal static class TeamRules
{
    // All team mutations share this transaction-scoped PostgreSQL lock. No schema change.
    internal static async Task<IDbContextTransaction> BeginAsync(TrackUpDataContext db, CancellationToken ct)
    {
        var tx = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.ReadCommitted, ct);
        try
        {
            await db.Database.ExecuteSqlRawAsync("SELECT pg_advisory_xact_lock(571053)", ct);
            return tx;
        }
        catch { await tx.DisposeAsync(); throw; }
    }

    internal static bool Eligible(Hackathons? h) => h is not null && h.IsPublished && !h.IsCancelled
        && string.Equals(h.RegistrationStatus.Trim(), "open", StringComparison.OrdinalIgnoreCase)
        && h.RegistrationDeadline > DateTime.UtcNow && h.EndDate > DateTime.UtcNow;

    internal static async Task<Hackathons> RequireEventAsync(TrackUpDataContext db, Guid id, CancellationToken ct)
    {
        var h = await db.Hackathons.SingleOrDefaultAsync(x => x.Id == id, ct);
        if (!Eligible(h)) throw new ValidationException("Recruitment is closed for this hackathon.");
        return h!;
    }

    internal static Task<bool> HasMembershipAsync(TrackUpDataContext db, Guid eventId, string userId, CancellationToken ct) =>
        db.Teams.AnyAsync(t => t.HackthonId == eventId && (t.OwnerId == userId || t.TeamMembers.Any(m => m.UserId == userId)), ct);

    internal static Task<bool> HasPendingAsync(TrackUpDataContext db, Guid eventId, string userId, CancellationToken ct, Guid? except = null) =>
        db.TeamJoinRequests.AnyAsync(r => r.Team.HackthonId == eventId && r.RequesterUserId == userId && r.Status == "Pending" && (except == null || r.Id != except), ct);

    internal static async Task<int> CountMembersAsync(TrackUpDataContext db, Teams team, CancellationToken ct) =>
        // Count owner even on legacy records missing the owner membership.
        1 + await db.TeamMembers.CountAsync(m => m.TeamId == team.Id && m.UserId != team.OwnerId, ct);

    internal static async Task ValidateDraftAsync(TrackUpDataContext db, TeamsDtos draft, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(draft.TeamName) || draft.TeamName.Trim().Length > 150 ||
            string.IsNullOrWhiteSpace(draft.TeamsDetails) || draft.TeamsDetails.Trim().Length > 1000)
            throw new ValidationException("Enter a team name and description within 150 and 1,000 characters.");
        if (draft.Skills == null || draft.Skills.Count == 0 || draft.Skills.Any(s => s == null || (s.skills ?? "").Trim().Length > 1000))
            throw new ValidationException("Choose at least one skill, with descriptions of up to 1,000 characters.");
        var ids = draft.Skills.Select(s => s.Id).Distinct().ToArray();
        if (ids.Length != draft.Skills.Count || await db.ITFields.CountAsync(i => ids.Contains(i.Id) && i.IsActive, ct) != ids.Length)
            throw new ValidationException("Choose valid, distinct IT fields.");
    }

    internal static string Name(ApplicationUser user)
    {
        var name = $"{user.FirstName} {user.LastName}".Trim();
        return name.Length == 0 ? "TrackUp member" : name;
    }
    internal static string? Avatar(ApplicationUser user) => user.AvatarMedia is null ? null : $"/media/{user.AvatarMedia.StorageKey}";
    internal static string Title(Hackathons? h, string language = "en") =>
        h?.Translations.FirstOrDefault(t => t.LanguageCode == language)?.Title
        ?? h?.Translations.FirstOrDefault(t => t.LanguageCode == "en")?.Title
        ?? h?.Translations.FirstOrDefault()?.Title ?? "Unavailable hackathon";
    internal static bool Visible(Hackathons? h) => h is not null && h.IsPublished && !h.IsCancelled;
}
