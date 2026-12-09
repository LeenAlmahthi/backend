using TrackUp.Api_.Application.DTOS.Hackathon;
using TrackUp.Api_.Application.Interfaces.Hackathon;
using TrackUp.Api_.Domain.Model.Hackathon;
using TrackUp.Api_.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace TrackUp.Api_.Infrastructure.Hackathon
{
    public class MyRequestService(TrackUpDataContext db) : IMyRequestService
    {

        public async Task<MyTeamRequestsResponseDto> GetMyRequestsAsync(
            string userId,
            string languageCode = "en",
            CancellationToken cancellationToken = default)
        {
            var requests = await db.TeamJoinRequests
                .AsNoTracking()
                .Where(r =>
                    r.RequesterUserId == userId ||
                    r.TeamOwnerId == userId)
                .Include(r => r.Team)
                .Include(r => r.Requester).ThenInclude(u => u.AvatarMedia)
                .Include(r => r.ITField)
                .OrderByDescending(r => r.CreatedAt)
                .ToListAsync(cancellationToken);

            var eventIds = requests.Select(r => r.Team.HackthonId).Distinct().ToArray();
            var events = await db.Hackathons.AsNoTracking().Where(h => eventIds.Contains(h.Id)).Include(h => h.Translations).ToDictionaryAsync(h => h.Id, cancellationToken);
            var mapped = new List<TeamJoinRequestResponseDto>();
            foreach (var r in requests)
            {
                var h = events.GetValueOrDefault(r.Team.HackthonId);
                var eligible = TeamRules.Eligible(h);
                var canAccept = r.TeamOwnerId == userId && r.Team.OwnerId == userId && r.Status == "Pending" && eligible
                    && r.Requester.EmailConfirmed && r.Requester.AccountStatus == "active"
                    && await TeamRules.CountMembersAsync(db, r.Team, cancellationToken) < r.Team.TeamSize
                    && await db.TeamITFields.AnyAsync(s => s.TeamId == r.TeamId && s.ITFieldId == r.ITFieldId && s.ITField.IsActive, cancellationToken)
                    && !await TeamRules.HasMembershipAsync(db, r.Team.HackthonId, r.RequesterUserId, cancellationToken)
                    && !await TeamRules.HasPendingAsync(db, r.Team.HackthonId, r.RequesterUserId, cancellationToken, r.Id);
                mapped.Add(new TeamJoinRequestResponseDto
                {
                    Id = r.Id,
                    TeamId = r.TeamId,
                    RequesterUserId = r.RequesterUserId,
                    RequesterName = TeamRules.Name(r.Requester),
                    RequesterAvatarUrl = TeamRules.Avatar(r.Requester),
                    OwnerId = r.TeamOwnerId,
                    TeamName = r.Team.TeamName,
                    HackathonId = r.Team.HackthonId,
                    HackathonTitle = TeamRules.Title(h, languageCode),
                    EventVisible = TeamRules.Visible(h), EventEligible = eligible, CanAccept = canAccept,
                    ITFieldId = r.ITFieldId,
                    ITFieldName = languageCode switch
                    {
                        "ar" => r.ITField.NameAr ?? r.ITField.NameEn,
                        "fr" => r.ITField.NameFr ?? r.ITField.NameEn,
                        _ => r.ITField.NameEn
                    },
                    Note = r.Note,
                    Status = r.Status,
                    CreatedAt = r.CreatedAt
                });
            }

            return new MyTeamRequestsResponseDto
            {
                SentRequests = mapped
                    .Where(r => r.RequesterUserId == userId)
                    .ToList(),

                ReceivedRequests = mapped
                    .Where(r => r.OwnerId == userId)
                    .ToList()
            };
        }

    }
}
