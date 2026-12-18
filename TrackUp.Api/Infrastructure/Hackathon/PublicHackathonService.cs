
using Microsoft.EntityFrameworkCore;
using TrackUp.Api_.Application.DTOS.Hackathon;
using TrackUp.Api_.Application.Interfaces.Hackathon;
using TrackUp.Api_.Common.Exceptions;
using TrackUp.Api_.Infrastructure.Data;

namespace TrackUp.Api_.Infrastructure.Hackathon;

public class PublicHackathonService(
    TrackUpDataContext db,
    HackathonManagementServiceHelper helper
) : IPublicHackathonService
{
    public async Task<HackathonSummaryDto> GetSummaryAsync(
        string languageCode, CancellationToken cancellationToken = default)
    {
        languageCode = languageCode.Trim().ToLowerInvariant();
        ValidateQuery(new HackathonQueryDto { LanguageCode = languageCode });
        var now = DateTime.UtcNow;
        var open = db.Hackathons.AsNoTracking().Where(h =>
            h.IsPublished && !h.IsCancelled &&
            h.RegistrationStatus.Trim().ToLower() == "open" &&
            h.RegistrationDeadline > now);
        var count = await open.CountAsync(cancellationToken);
        var deadlines = await open.OrderBy(h => h.RegistrationDeadline).ThenBy(h => h.Id)
            .Take(10)
            .Select(h => new HackathonDeadlineDto
            {
                Id = h.Id,
                Title = h.Translations.Where(t => t.LanguageCode == languageCode)
                    .Select(t => t.Title).FirstOrDefault() ??
                    h.Translations.Where(t => t.LanguageCode == "en")
                    .Select(t => t.Title).FirstOrDefault() ?? string.Empty,
                RegistrationDeadline = h.RegistrationDeadline,
                LogoUrl = h.ImageMedia == null
                    ? null
                    : "/media/" + h.ImageMedia.StorageKey,
                ImageUrl = h.ImageMedia == null
                    ? null
                    : "/media/" + h.ImageMedia.StorageKey
            }).ToListAsync(cancellationToken);
        return new HackathonSummaryDto { OpenCount = count, Deadlines = deadlines };
    }

    public async Task<HackathonQueryResponseDto> GetHackathonsAsync(
        HackathonQueryDto query,
        CancellationToken cancellationToken = default)
    {
        ValidateQuery(query);

        var now = DateTime.UtcNow;

        IQueryable<Hackathons> hackathons = db.Hackathons
            .AsNoTracking()
            .Include(h => h.Translations)
            .Include(h => h.ITFields)
            .Include(h => h.ImageMedia)
            .Where(h => h.IsPublished && !h.IsCancelled);

        // Search
        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var search = query.Search.Trim().ToLower();

            hackathons = hackathons.Where(h =>
                h.Translations.Any(t =>
                    (t.Title != null && t.Title.ToLower().Contains(search)) ||
                    (t.Description != null && t.Description.ToLower().Contains(search)) ||
                    (t.Organizer != null && t.Organizer.ToLower().Contains(search))
                ));
        }

        // Delivery method
        if (!string.IsNullOrWhiteSpace(query.DeliveryMethod))
        {
            var delivery = query.DeliveryMethod.Trim().ToLower();

            hackathons = hackathons.Where(h =>
                h.DeliveryMethod.ToLower() == delivery);
        }

        // Location
        if (!string.IsNullOrWhiteSpace(query.Location))
        {
            var location = query.Location.Trim().ToLower();

            hackathons = hackathons.Where(h =>
                h.Translations.Any(t =>
                    t.Location != null &&
                    t.Location.ToLower().Contains(location)));
        }

        // Date range
        if (query.From.HasValue)
        {
            var from = DateTime.SpecifyKind(query.From.Value.Date, DateTimeKind.Utc);

            hackathons = hackathons.Where(h =>
                h.StartDate >= from);
        }

        if (query.To.HasValue)
        {
            var to = DateTime.SpecifyKind(query.To.Value.Date.AddDays(1), DateTimeKind.Utc);

            hackathons = hackathons.Where(h =>
                h.StartDate < to);
        }

        // ITField
        if (query.ITFieldId.HasValue)
        {
            var itFieldId = query.ITFieldId.Value;

            hackathons = hackathons.Where(h =>
                h.ITFields.Any(i => i.Id == itFieldId));
        }

        // Upcoming / Past
        if (!string.IsNullOrWhiteSpace(query.Period))
        {
            var period = query.Period.Trim().ToLower();

            hackathons = period switch
            {
                "upcoming" => hackathons.Where(h => h.EndDate >= now),
                "past" => hackathons.Where(h => h.EndDate < now),
                _ => throw new ValidationException(
                    "Period must be 'upcoming' or 'past'.")
            };
        }

        // Sorting
        hackathons = query.SortBy?.Trim().ToLower() switch
        {
            null or "" or "start" => hackathons.OrderBy(h => h.StartDate).ThenBy(h => h.Id),

            "newest" => throw new ValidationException(
                "Newest sorting requires a CreatedAt property."),

            _ => throw new ValidationException(
                "Invalid sorting option.")
        };

        var totalCount = await hackathons.CountAsync(cancellationToken);

        var items = await hackathons
            .Skip((query.PageNumber - 1) * query.PageSize)
            .Take(query.PageSize)
            .ToListAsync(cancellationToken);

        return new HackathonQueryResponseDto
        {
            Items = items.Select(h => MapToPublicResponse(h, query.LanguageCode)).ToList(),
            //Items = items.Select(helper.MapToResponse).ToList(),
            TotalCount = totalCount,
            PageNumber = query.PageNumber,
            PageSize = query.PageSize
        };
    }

    public async Task<PublicHackathonResponseDto?> GetHackathonByIdAsync(
        Guid id,
        string languageCode ,
        CancellationToken cancellationToken = default)
    {
        var hackathon = await db.Hackathons
            .AsNoTracking()
            .Include(h => h.Translations)
            .Include(h => h.ITFields)
            .Include(h => h.ImageMedia)
            .Include(h => h.Teams)
            .FirstOrDefaultAsync(
                h => h.Id == id &&
                     (h.IsPublished || h.IsCancelled),
                cancellationToken);

        return hackathon is null
            ? null
            : MapToPublicResponse(hackathon, languageCode);
    }
    public async Task<bool> SaveHackathonAsync(
    Guid hackathonId,
    string userId,
    CancellationToken cancellationToken = default)
    {
        var hackathonExists = await db.Hackathons.AnyAsync(
            h => h.Id == hackathonId &&
                 h.IsPublished &&
                 !h.IsCancelled,
            cancellationToken);

        if (!hackathonExists)
            return false;

        var alreadySaved = await db.SavedHackathons.AnyAsync(
            s => s.HackathonId == hackathonId &&
                 s.UserId == userId,
            cancellationToken);

        if (alreadySaved)
            return false;

        db.SavedHackathons.Add(new SavedHackathon
        {
            HackathonId = hackathonId,
            UserId = userId,
            SavedAt = DateTimeOffset.UtcNow
        });

        await db.SaveChangesAsync(cancellationToken);

        return true;
    }

    public async Task<bool> UnsaveHackathonAsync(
        Guid hackathonId,
        string userId,
        CancellationToken cancellationToken = default)
    {
        var savedHackathon = await db.SavedHackathons.FirstOrDefaultAsync(
            s => s.HackathonId == hackathonId &&
                 s.UserId == userId,
            cancellationToken);

        if (savedHackathon is null)
            return false;

        db.SavedHackathons.Remove(savedHackathon);

        await db.SaveChangesAsync(cancellationToken);

        return true;
    }

    private static PublicHackathonResponseDto MapToPublicResponse(
    Hackathons hackathon,
    string languageCode)
    {
        return new PublicHackathonResponseDto
        {
            Id = hackathon.Id,
            Status = hackathon.Status,
            IsPublished = hackathon.IsPublished,
            IsCancelled = hackathon.IsCancelled,
            CancellationReason = hackathon.CancellationReason,
            CancelledAt = hackathon.CancelledAt,
            RegistrationDeadline = hackathon.RegistrationDeadline,
            RegistrationStatus = hackathon.RegistrationStatus,
            ImageId = hackathon.ImageId,
            LogoUrl = hackathon.ImageMedia is null
                ? null
                : $"/media/{hackathon.ImageMedia.StorageKey}",
            ImageUrl = hackathon.ImageMedia is null
                ? null
                : $"/media/{hackathon.ImageMedia.StorageKey}",
            DeliveryMethod = hackathon.DeliveryMethod,
            Giveaway = hackathon.Giveaway,
            RegistrationUrl = hackathon.RegistrationUrl,
            StartDate = hackathon.StartDate,
            EndDate = hackathon.EndDate,
            TeamSize = hackathon.TeamSize,

            Translations = hackathon.Translations
                .Where(t => t.LanguageCode == languageCode || t.LanguageCode == "en")
                .OrderByDescending(t => t.LanguageCode == languageCode).Take(1)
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

            ITFields = hackathon.ITFields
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
        };
    }
    private static void ValidateQuery(HackathonQueryDto query)
    {
        if (query is null)
            throw new ValidationException("Query cannot be null.");

        if (query.PageNumber < 1)
            throw new ValidationException(
                "Page number must be greater than zero.");
        if (!new[] { "en", "ar", "fr" }
            .Contains(query.LanguageCode?.Trim().ToLower()))
        {
            throw new ValidationException(
                "Language must be en, ar, or fr.");
        }
        if (query.PageSize < 1 || query.PageSize > 50)
            throw new ValidationException(
                "Page size must be between 1 and 50.");

        if (query.From.HasValue &&
            query.To.HasValue &&
            query.From.Value.Date > query.To.Value.Date)
        {
            throw new ValidationException(
                "From date cannot be after To date.");
        }
    }
}
