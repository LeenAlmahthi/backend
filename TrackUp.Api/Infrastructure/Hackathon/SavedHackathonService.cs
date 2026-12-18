using Microsoft.EntityFrameworkCore;
using TrackUp.Api_.Application.DTOS.Hackathon;
using TrackUp.Api_.Application.Interfaces.Hackathon;
using TrackUp.Api_.Domain.Model.Hackathon;
using TrackUp.Api_.Infrastructure.Data;

namespace TrackUp.Api_.Infrastructure.Hackathon;

public class SavedHackathonService(
    TrackUpDataContext db
) : ISavedHackathonService
{
    public async Task<List<PublicHackathonResponseDto>> GetSavedHackathonsAsync(
        string userId,
        string languageCode = "en",
        CancellationToken cancellationToken = default)
    {
        var hackathons = await db.Hackathons
        .AsNoTracking()
        .Where(h => db.SavedHackathons.Any(s =>
            s.HackathonId == h.Id &&
            s.UserId == userId))
        .Include(h => h.Translations)
        .Include(h => h.ITFields)
        .Include(h => h.ImageMedia)
        .OrderByDescending(h => db.SavedHackathons
            .Where(s => s.HackathonId == h.Id && s.UserId == userId)
            .Select(s => s.SavedAt)
            .FirstOrDefault())
        .ToListAsync(cancellationToken);

        return hackathons.Select(h => new PublicHackathonResponseDto
        {
            Id = h.Id,
            Status = h.Status,
            IsPublished = h.IsPublished,
            IsCancelled = h.IsCancelled,
            CancellationReason = h.CancellationReason,
            CancelledAt = h.CancelledAt,
            RegistrationDeadline = h.RegistrationDeadline,
            RegistrationStatus = h.RegistrationStatus,
            ImageId = h.ImageId,
            LogoUrl = h.ImageMedia is null
                ? null
                : $"/media/{h.ImageMedia.StorageKey}",
            ImageUrl = h.ImageMedia is null
                ? null
                : $"/media/{h.ImageMedia.StorageKey}",
            DeliveryMethod = h.DeliveryMethod,
            Giveaway = h.Giveaway,
            RegistrationUrl = h.RegistrationUrl,
            StartDate = h.StartDate,
            EndDate = h.EndDate,
            TeamSize = h.TeamSize,

            Translations = h.Translations
                .Where(t => t.LanguageCode == languageCode)
                .Select(t => new CreateHackathonTranslationDto
                {
                    LanguageCode = t.LanguageCode,
                    Title = t.Title,
                    Description = t.Description,
                    Organizer = t.Organizer,
                    Location = t.Location,
                    Prizes = t.Prizes
                })
                .ToList(),

            ITFields = h.ITFields
                .Select(i => new PublicHackathonITFieldResponseDto
                {
                    Id = i.Id,
                    Code = i.Code,
                    Name = languageCode switch
                    {
                        "ar" => i.NameAr ?? i.NameEn,
                        "fr" => i.NameFr ?? i.NameEn,
                        _ => i.NameEn
                    }
                })
                .ToList()

        }).ToList();
    }
}
