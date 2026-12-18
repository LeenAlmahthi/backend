using Microsoft.EntityFrameworkCore;
using TrackUp.Api_.Application.DTOS.Hackathon;
using TrackUp.Api_.Application.Interfaces.Hackathon;
using TrackUp.Api_.Common.Exceptions;
using TrackUp.Api_.Domain.Model.Hackathon;
using TrackUp.Api_.Infrastructure.Data;

namespace TrackUp.Api_.Infrastructure.Hackathon;

public class TeamJoinRequestService(TrackUpDataContext db) : ITeamJoinRequestService
{
    public async Task SendRequestAsync(Guid teamId, CreateTeamJoinRequestDto request, string requesterId, CancellationToken cancellationToken = default)
    {
        var ct = cancellationToken;
        await using var tx = await TeamRules.BeginAsync(db, ct);
        var team = await db.Teams.FirstOrDefaultAsync(t => t.Id == teamId, ct);
        if (team is null || !await db.Users.AnyAsync(u => u.Id == team.OwnerId && u.AccountStatus == "active", ct)) throw new ValidationException("Team not found.");
        await TeamRules.RequireEventAsync(db, team.HackthonId, ct);
        if (await TeamRules.CountMembersAsync(db, team, ct) >= team.TeamSize) throw new ValidationException("This team is full.");
        if (!await db.TeamITFields.AnyAsync(s => s.TeamId == teamId && s.ITFieldId == request.ITFieldId && s.ITField.IsActive, ct))
            throw new ValidationException("Choose a skill required by this team.");
        if (await TeamRules.HasMembershipAsync(db, team.HackthonId, requesterId, ct) || await TeamRules.HasPendingAsync(db, team.HackthonId, requesterId, ct))
            throw new ValidationException("You already have a team or pending request for this hackathon.");
        if (request.Note?.Length > 500) throw new ValidationException("Use at most 500 characters for the note.");
        db.TeamJoinRequests.Add(new TeamJoinRequest { Id = Guid.NewGuid(), TeamId = teamId, TeamOwnerId = team.OwnerId, RequesterUserId = requesterId, ITFieldId = request.ITFieldId, Note = request.Note?.Trim(), Status = "Pending", CreatedAt = DateTime.UtcNow });
        await db.SaveChangesAsync(ct); await tx.CommitAsync(ct);
    }

    public Task<bool> AcceptRequestAsync(Guid requestId, string ownerId, CancellationToken cancellationToken = default) => RespondAsync(requestId, ownerId, "Accepted", cancellationToken);
    public Task<bool> RejectRequestAsync(Guid requestId, string ownerId, CancellationToken cancellationToken = default) => RespondAsync(requestId, ownerId, "Rejected", cancellationToken);
    public Task<bool> CancelRequestAsync(Guid requestId, string requesterId, CancellationToken cancellationToken = default) => RespondAsync(requestId, requesterId, "Cancelled", cancellationToken);

    private async Task<bool> RespondAsync(Guid id, string userId, string status, CancellationToken ct)
    {
        await using var tx = await TeamRules.BeginAsync(db, ct);
        var request = await db.TeamJoinRequests.Include(r => r.Team).Include(r => r.Requester).FirstOrDefaultAsync(r => r.Id == id, ct);
        if (request is null || (status == "Cancelled" ? request.RequesterUserId != userId : request.TeamOwnerId != userId || request.Team.OwnerId != userId)) return false;
        if (request.Status != "Pending") throw new ValidationException("Only pending requests can be managed.");
        var team = request.Team;
        await TeamRules.RequireEventAsync(db, team.HackthonId, ct);
        if (status == "Accepted")
        {
            if (!request.Requester.EmailConfirmed || request.Requester.AccountStatus != "active") throw new ValidationException("The applicant is not eligible.");
            if (await TeamRules.CountMembersAsync(db, team, ct) >= team.TeamSize) throw new ValidationException("This team is full.");
            if (!await db.TeamITFields.AnyAsync(s => s.TeamId == team.Id && s.ITFieldId == request.ITFieldId && s.ITField.IsActive, ct)) throw new ValidationException("The requested skill is no longer available.");
            if (await TeamRules.HasMembershipAsync(db, team.HackthonId, request.RequesterUserId, ct) || await TeamRules.HasPendingAsync(db, team.HackthonId, request.RequesterUserId, ct, request.Id)) throw new ValidationException("The applicant already has a team or another pending request.");
            db.TeamMembers.Add(new TeamMember { TeamId = team.Id, UserId = request.RequesterUserId, JoinedAt = DateTime.UtcNow });
        }
        request.Status = status; request.RespondedAt = DateTime.UtcNow;
        await db.SaveChangesAsync(ct); await tx.CommitAsync(ct); return true;
    }
}
