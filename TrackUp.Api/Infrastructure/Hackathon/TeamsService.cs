using TrackUp.Api_.Application.DTOS.Hackathon;
using TrackUp.Api_.Application.Interfaces.Hackathon;
using TrackUp.Api_.Domain.Model.Hackathon;
using TrackUp.Api_.Infrastructure.Data;
using TrackUp.Api_.Common.Exceptions;
using Microsoft.EntityFrameworkCore;

namespace TrackUp.Api_.Infrastructure.Hackathon;

public class TeamsService(TrackUpDataContext Db) : ITeamsService
{
    public async Task<List<TeamResponseDto>?> GetTeamAsync(Guid hackthonId, CancellationToken cancellationToken = default)
    {
        if (!await Db.Hackathons.AnyAsync(h => h.Id == hackthonId && h.IsPublished && !h.IsCancelled, cancellationToken)) return null;
        return await MapTeamsAsync(Db.Teams.Where(t => t.HackthonId == hackthonId && Db.Users.Any(u => u.Id == t.OwnerId && u.AccountStatus == "active")), "en", cancellationToken);
    }

    public Task<List<TeamResponseDto>> GetMyTeamsAsync(string userId, string languageCode = "en", CancellationToken cancellationToken = default) =>
        MapTeamsAsync(Db.Teams.Where(t => t.OwnerId == userId || t.TeamMembers.Any(m => m.UserId == userId)), languageCode, cancellationToken);

    private async Task<List<TeamResponseDto>> MapTeamsAsync(IQueryable<Teams> query, string language, CancellationToken ct)
    {
        var teams = await query.AsNoTracking().Include(t => t.Skills).ThenInclude(s => s.ITField)
            .Include(t => t.TeamMembers).ThenInclude(m => m.User).ThenInclude(u => u.AvatarMedia)
            .AsSplitQuery().OrderBy(t => t.TeamName).ThenBy(t => t.Id).ToListAsync(ct);
        var eventIds = teams.Select(t => t.HackthonId).Distinct().ToArray();
        var events = await Db.Hackathons.AsNoTracking().Where(h => eventIds.Contains(h.Id)).Include(h => h.Translations).ToDictionaryAsync(h => h.Id, ct);
        var ownerIds = teams.Select(t => t.OwnerId).Distinct().ToArray();
        var owners = await Db.Users.AsNoTracking().Where(u => ownerIds.Contains(u.Id)).Include(u => u.AvatarMedia).ToDictionaryAsync(u => u.Id, ct);
        return teams.Select(t => {
            var h = events.GetValueOrDefault(t.HackthonId);
            var owner = owners.GetValueOrDefault(t.OwnerId);
            var members = t.TeamMembers.Where(m => m.UserId != t.OwnerId).OrderBy(m => m.JoinedAt).Select(m => new TeamMemberResponseDto {
                UserId = m.UserId, Name = TeamRules.Name(m.User), AvatarUrl = TeamRules.Avatar(m.User)
            }).ToList();
            members.Insert(0, new TeamMemberResponseDto { UserId = t.OwnerId, Name = owner is null ? "TrackUp member" : TeamRules.Name(owner), AvatarUrl = owner is null ? null : TeamRules.Avatar(owner) });
            return new TeamResponseDto {
                Id = t.Id, HackathonId = t.HackthonId, HackathonTitle = TeamRules.Title(h, language), EventVisible = TeamRules.Visible(h), EventEligible = TeamRules.Eligible(h),
                OwnerId = t.OwnerId, TeamName = t.TeamName, Description = t.Description, TeamSize = t.TeamSize, Members = members,
                Skills = t.Skills.Select(s => new TeamSkillResponseDto { ITFieldId = s.ITFieldId, IsActive = s.ITField.IsActive, ITFieldName = language switch { "ar" => s.ITField.NameAr ?? s.ITField.NameEn, "fr" => s.ITField.NameFr ?? s.ITField.NameEn, _ => s.ITField.NameEn }, Description = s.Description }).ToList()
            };
        }).ToList();
    }

    public async Task<Guid?> CreateTeamAsync(TeamsDtos request, string ID, CancellationToken cancellationToken = default)
    {
        var ct = cancellationToken;
        await using var tx = await TeamRules.BeginAsync(Db, ct);
        var h = await TeamRules.RequireEventAsync(Db, request.HackthonId, ct);
        if (request.TeamSize < 2 || request.TeamSize > h.TeamSize) throw new ValidationException($"Team capacity must be between 2 and {h.TeamSize}.");
        await TeamRules.ValidateDraftAsync(Db, request, ct);
        if (await TeamRules.HasMembershipAsync(Db, h.Id, ID, ct) || await TeamRules.HasPendingAsync(Db, h.Id, ID, ct))
            throw new ValidationException("You already have a team or pending request for this hackathon.");
        var team = new Teams { Id = Guid.NewGuid(), HackthonId = h.Id, OwnerId = ID, TeamName = request.TeamName.Trim(), Description = request.TeamsDetails.Trim(), TeamSize = request.TeamSize };
        Db.Teams.Add(team);
        Db.TeamMembers.Add(new TeamMember { TeamId = team.Id, UserId = ID, JoinedAt = DateTime.UtcNow });
        foreach (var skill in request.Skills) Db.TeamITFields.Add(new TeamITFields { Id = Guid.NewGuid(), HackthonId = h.Id, TeamId = team.Id, ITFieldId = skill.Id, Description = (skill.skills ?? "").Trim() });
        await Db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return team.Id;
    }

    public async Task<bool> EditTeamAsync(Guid teamId, TeamsDtos request, string userId, CancellationToken cancellationToken = default)
    {
        var ct = cancellationToken;
        await using var tx = await TeamRules.BeginAsync(Db, ct);
        var team = await Db.Teams.Include(t => t.Skills).FirstOrDefaultAsync(t => t.Id == teamId && t.OwnerId == userId, ct);
        if (team is null) return false;
        await TeamRules.RequireEventAsync(Db, team.HackthonId, ct);
        if (request.HackthonId != team.HackthonId || request.TeamSize != team.TeamSize) throw new ValidationException("Hackathon and team capacity cannot be changed.");
        await TeamRules.ValidateDraftAsync(Db, request, ct);
        var ids = request.Skills.Select(s => s.Id).ToArray();
        if (await Db.TeamJoinRequests.AnyAsync(r => r.TeamId == teamId && r.Status == "Pending" && !ids.Contains(r.ITFieldId), ct))
            throw new ValidationException("Resolve pending requests for a skill before removing it.");
        Db.TeamITFields.RemoveRange(team.Skills.Where(s => !ids.Contains(s.ITFieldId)).ToList());
        foreach (var skill in request.Skills)
        {
            var existing = team.Skills.FirstOrDefault(s => s.ITFieldId == skill.Id);
            if (existing is not null) existing.Description = (skill.skills ?? "").Trim();
            else Db.TeamITFields.Add(new TeamITFields { Id = Guid.NewGuid(), HackthonId = team.HackthonId, TeamId = team.Id, ITFieldId = skill.Id, Description = (skill.skills ?? "").Trim() });
        }
        team.TeamName = request.TeamName.Trim(); team.Description = request.TeamsDetails.Trim();
        await Db.SaveChangesAsync(ct); await tx.CommitAsync(ct); return true;
    }

    public async Task<bool> DeleteTeamAsync(Guid teamId, string userId, CancellationToken cancellationToken = default)
    {
        var ct = cancellationToken;
        await using var tx = await TeamRules.BeginAsync(Db, ct);
        var team = await Db.Teams.FirstOrDefaultAsync(t => t.Id == teamId && t.OwnerId == userId, ct);
        if (team is null) return false;
        await TeamRules.RequireEventAsync(Db, team.HackthonId, ct);
        Db.TeamITFields.RemoveRange(await Db.TeamITFields.Where(s => s.TeamId == teamId).ToListAsync(ct));
        Db.Teams.Remove(team);
        await Db.SaveChangesAsync(ct); await tx.CommitAsync(ct); return true;
    }
}
