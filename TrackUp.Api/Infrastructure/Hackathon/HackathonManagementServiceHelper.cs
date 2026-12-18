using TrackUp.Api_.Application.DTOS.Hackathon;
using TrackUp.Api_.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using TrackUp.Api_.Common.Exceptions;

namespace TrackUp.Api_.Infrastructure.Hackathon
{
    public class HackathonManagementServiceHelper(TrackUpDataContext db)
    {

        public  void UpdateTranslations(
            Hackathons hackathon,
            List<UpdateHackathonTranslationDto>? translations)
        {
            if (translations is null)
                return;

            foreach (var item in translations)
            {
                var languageCode = item.LanguageCode.Trim().ToLowerInvariant();

                var translation = hackathon.Translations
                    .FirstOrDefault(t => t.LanguageCode == languageCode);

                if (translation is null)
                {
                    if (string.IsNullOrWhiteSpace(item.Title) || string.IsNullOrWhiteSpace(item.Description) || string.IsNullOrWhiteSpace(item.Organizer))
                        throw new ValidationException("A new translation needs a title, description and organizer.");
                    translation = new TrackUp.Api_.Domain.Model.Hackathon.HackathonTranslation { LanguageCode = languageCode };
                    hackathon.Translations.Add(translation);
                }

                if (item.Title is not null)
                    translation.Title = item.Title.Trim();

                if (item.Description is not null)
                    translation.Description = item.Description.Trim();

                if (item.Organizer is not null)
                    translation.Organizer = item.Organizer.Trim();

                if (item.Location is not null)
                    translation.Location = item.Location;

                if (item.Prizes is not null)
                    translation.Prizes = item.Prizes;
            }
        }
        public async Task UpdateITFieldsAsync(
           Hackathons hackathon,
           List<Guid>? itFieldIds,
           CancellationToken cancellationToken)
        {
            if (itFieldIds is null)
                return;

            var itFields = await db.ITFields
                .Where(x => itFieldIds.Contains(x.Id) && x.IsActive)
                .ToListAsync(cancellationToken);

            if (itFields.Count != itFieldIds.Count)
                throw new ValidationException(
                    "One or more ITFields do not exist or are inactive.");

            hackathon.ITFields.Clear();

            foreach (var field in itFields)
                hackathon.ITFields.Add(field);
        }
        public async Task UpdateImageAsync(
            Hackathons hackathon,
            Guid? imageId,
            CancellationToken cancellationToken)
        {
            if (!imageId.HasValue)
                return;

            var image = await db.MediaFiles
                .SingleOrDefaultAsync(
                    x => x.Id == imageId.Value && x.Purpose == "hackathon",
                    cancellationToken);

            if (image is null)
                throw new ValidationException("Image not found.");

            hackathon.ImageId = imageId;
            hackathon.ImageMedia = image;
        }
        public void UpdateBasicProperties(
            Hackathons hackathon,
            UpdateHackathonDto request)
        {
            if (request.RegistrationDeadline.HasValue)
                hackathon.RegistrationDeadline = request.RegistrationDeadline.Value;

            if (request.RegistrationStatus is not null)
                hackathon.RegistrationStatus = request.RegistrationStatus;

            if (request.Status is not null)
                hackathon.Status = request.Status;

            if (request.DeliveryMethod is not null)
                hackathon.DeliveryMethod = request.DeliveryMethod;

            if (request.Giveaway is not null)
                hackathon.Giveaway = request.Giveaway;

            if (request.RegistrationUrl is not null)
                hackathon.RegistrationUrl = request.RegistrationUrl;

            if (request.StartDate.HasValue)
                hackathon.StartDate = request.StartDate.Value;

            if (request.EndDate.HasValue)
                hackathon.EndDate = request.EndDate.Value;

            if (request.TeamSize.HasValue)
                hackathon.TeamSize = request.TeamSize.Value;
        }
        public  void ValidateHackathonDates(Hackathons hackathon)
        {
            if (hackathon.StartDate >= hackathon.EndDate)
                throw new ValidationException("End date must be after start date.");

            if (hackathon.RegistrationDeadline >= hackathon.StartDate)
                throw new ValidationException(
                    "Registration deadline must be before the Hackathon starts.");
        }
        public  HackathonResponseDto MapToResponse(Hackathons hackathon)
        {
            return new HackathonResponseDto
            {
                Id = hackathon.Id,

                RegistrationDeadline = hackathon.RegistrationDeadline,
                RegistrationStatus = hackathon.RegistrationStatus,

                ImageId = hackathon.ImageId,
                LogoUrl = hackathon.ImageMedia is null
                    ? null
                    : $"/media/{hackathon.ImageMedia.StorageKey}",
                ImageUrl = hackathon.ImageMedia is null
                    ? null
                    : $"/media/{hackathon.ImageMedia.StorageKey}",

                Status = hackathon.Status,
                IsPublished = hackathon.IsPublished,
                IsCancelled = hackathon.IsCancelled,

                CancellationReason = hackathon.CancellationReason,
                CancelledAt = hackathon.CancelledAt,

                DeliveryMethod = hackathon.DeliveryMethod,
                Giveaway = hackathon.Giveaway,
                RegistrationUrl = hackathon.RegistrationUrl,

                StartDate = hackathon.StartDate,
                EndDate = hackathon.EndDate,
                TeamSize = hackathon.TeamSize,

                Translations = hackathon.Translations.Select(t =>
                    new CreateHackathonTranslationDto
                    {
                        LanguageCode = t.LanguageCode,
                        Title = t.Title,
                        Description = t.Description,
                        Organizer = t.Organizer,
                        Location = t.Location,
                        Prizes = t.Prizes
                    }).ToList(),

                ITFields = hackathon.ITFields.Select(i =>
                    new HackathonITFieldResponseDto
                    {
                        Id = i.Id,
                        Code = i.Code,
                        NameEn = i.NameEn,
                        NameAr = i.NameAr,
                        NameFr = i.NameFr
                    }).ToList(),
            };
        }
    }
}
