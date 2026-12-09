using TrackUp.Api_.Infrastructure.Data;
using TrackUp.Api_.Application.DTOS.Hackathon;
using TrackUp.Api_.Domain.Model.Hackathon;
using Microsoft.EntityFrameworkCore;
using TrackUp.Api_.Common.Exceptions;

using TrackUp.Api_.Application.Interfaces.Hackathon;

namespace TrackUp.Api_.Infrastructure.Hackathon
{
    public class HackathonManagementService(TrackUpDataContext db, HackathonManagementServiceHelper Helper) : IHackathonManagementService
    {
        public async Task<Guid?> CreateHackathonAsync(CreateHackathonDto request, CancellationToken cancellationToken = default)
        {
            ValidationHackathonService.ValidateHackathonRequest(request);

            var itFields = await db.ITFields
                .Where(x => request.ITFieldIds.Contains(x.Id) && x.IsActive)
                .ToListAsync(cancellationToken);

            if (itFields.Count != request.ITFieldIds.Distinct().Count())
                throw new ValidationException("One or more ITFields do not exist or are inactive.");
            if (request.ImageId.HasValue)
            {
                var imageExists = await db.MediaFiles
                    .AnyAsync(x => x.Id == request.ImageId.Value, cancellationToken);

                if (!imageExists)
                    throw new ValidationException("The selected image does not exist.");
            }
            var hackathon = new Hackathons
            {
                RegistrationDeadline = request.RegistrationDeadline,
                RegistrationStatus = request.RegistrationStatus,
                ImageId = request.ImageId,
                Status = request.Status,
                DeliveryMethod = request.DeliveryMethod,
                Giveaway = request.Giveaway,
                IsPublished = true,
                RegistrationUrl = request.RegistrationUrl,
                StartDate = request.StartDate,
                EndDate = request.EndDate,
                TeamSize = request.TeamSize,

                ITFields = itFields,

                Translations = request.Translations.Select(t => new HackathonTranslation
                {
                    LanguageCode = t.LanguageCode.Trim().ToLowerInvariant(),
                    Title = t.Title.Trim(),
                    Description = t.Description.Trim(),
                    Organizer = t.Organizer.Trim(),
                    Location = t.Location,
                    Prizes = t.Prizes
                }).ToList()
            };

            await db.Hackathons.AddAsync(hackathon, cancellationToken);
            await db.SaveChangesAsync(cancellationToken);

            return hackathon.Id;
        }
        public async Task<bool> RepublishHackathonAsync(Guid id, CancellationToken cancellationToken = default)
        {
            var hackathon = await db.Hackathons
                .FirstOrDefaultAsync(h => h.Id == id, cancellationToken);

            if (hackathon is null)
                throw new ValidationException("Hackathon not found.");

            if (hackathon.IsCancelled)
                throw new ValidationException(
                    "Cancelled hackathons cannot be published.");

            if (hackathon.IsPublished)
                throw new ValidationException(
                    "Hackathon is already published.");

            hackathon.IsPublished = true;

            await db.SaveChangesAsync(cancellationToken);

            return true;
        }
        public async Task<bool> UnpublishHackathonAsync(
    Guid id,
    CancellationToken cancellationToken = default)
        {
            var hackathon = await db.Hackathons
                .FirstOrDefaultAsync(h => h.Id == id, cancellationToken);

            if (hackathon is null)
                throw new ValidationException("Hackathon not found.");

            if (hackathon.IsCancelled)
                throw new ValidationException(
                    "Cancelled hackathons cannot be unpublished.");

            if (!hackathon.IsPublished)
                throw new ValidationException(
                    "Hackathon is already unpublished.");

            hackathon.IsPublished = false;

            await db.SaveChangesAsync(cancellationToken);

            return true;
        }
        public async Task<bool> CancelHackathonAsync(
    Guid id,
    CancelHackathonDto request,
    CancellationToken cancellationToken = default)
        {
            var hackathon = await db.Hackathons
                .FirstOrDefaultAsync(h => h.Id == id, cancellationToken);

            if (hackathon is null)
                throw new ValidationException("Hackathon not found.");

            if (hackathon.IsCancelled)
                throw new ValidationException(
                    "Hackathon is already cancelled.");

            if (string.IsNullOrWhiteSpace(request.Reason))
                throw new ValidationException(
                    "Cancellation reason is required.");

            hackathon.IsCancelled = true;
            hackathon.IsPublished = false;
            hackathon.CancellationReason = request.Reason.Trim();
            hackathon.CancelledAt = DateTime.UtcNow;

            await db.SaveChangesAsync(cancellationToken);

            return true;
        }
        public async Task<HackathonResponseDto?> GetHackathonByIdAsync(Guid id, CancellationToken cancellationToken = default)
        {
            var hackathon = await db.Hackathons
                      .AsNoTracking()
                      .Include(h => h.Translations)
                      .Include(h => h.ITFields)
                      .Include(h => h.Teams)
                      .FirstOrDefaultAsync(h => h.Id == id, cancellationToken);

            return hackathon is null ? null : Helper.MapToResponse(hackathon);
        }
        public async Task<List<HackathonResponseDto>?> GetHackathonsAsync(CancellationToken cancellationToken = default)
        {
            var hackathons = await db.Hackathons
             .AsNoTracking()
             .Include(h => h.Translations)
             .Include(h => h.ITFields)
             .ToListAsync(cancellationToken);

            return hackathons.Select(Helper.MapToResponse).ToList();
           
        }
        public async Task<HackathonResponseDto?> UpdateHackathonAsync(Guid id, UpdateHackathonDto request, CancellationToken cancellationToken = default)
        {
            ValidationHackathonService.ValidateUpdateHackathonRequest(request);

            var hackathon = await db.Hackathons
                .Include(h => h.Translations)
                .Include(h => h.ITFields)
                .FirstOrDefaultAsync(h => h.Id == id, cancellationToken);

            if (hackathon is null)
                return null;

            if (hackathon.IsCancelled)
                throw new ValidationException(
                    "Cancelled hackathons cannot be updated.");

            Helper.UpdateBasicProperties(hackathon, request);

            Helper.ValidateHackathonDates(hackathon);

            await Helper.UpdateImageAsync(hackathon, request.ImageId, cancellationToken);

            await Helper.UpdateITFieldsAsync(
                hackathon, request.ITFieldIds, cancellationToken);

            Helper.UpdateTranslations(hackathon, request.Translations);

            await db.SaveChangesAsync(cancellationToken);

            return Helper.MapToResponse(hackathon);
        }
        public async Task<bool> DeleteHackathonAsync(Guid id, CancellationToken cancellationToken = default)
        {
            var hackathon = await db.Hackathons
        .FirstOrDefaultAsync(h => h.Id == id, cancellationToken);

            if (hackathon is null)
                return false;

            if (hackathon.IsPublished || hackathon.IsCancelled)
                throw new ValidationException(
                    "Only draft or unpublished hackathons can be deleted.");

            db.Hackathons.Remove(hackathon);

            await db.SaveChangesAsync(cancellationToken);

            return true;
        }
    }
}
