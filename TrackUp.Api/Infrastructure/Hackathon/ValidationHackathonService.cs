using TrackUp.Api_.Application.DTOS.Hackathon;
using TrackUp.Api_.Common.Exceptions;

namespace TrackUp.Api_.Infrastructure.Hackathon
{
    public static class ValidationHackathonService
    {
        public static void ValidateHackathonRequest(CreateHackathonDto request)
        {
            if (request is null)
                throw new ValidationException("Request cannot be null.");

            if (request.StartDate >= request.EndDate)
                throw new ValidationException(
                    "End date must be after start date.");

            if (request.RegistrationDeadline >= request.StartDate)
                throw new ValidationException(
                    "Registration deadline must be before the Hackathon starts.");

            if (request.TeamSize <= 0)
                throw new ValidationException(
                    "Team size must be greater than zero.");

            if (string.IsNullOrWhiteSpace(request.RegistrationStatus))
                throw new ValidationException(
                    "Registration status is required.");

            if (string.IsNullOrWhiteSpace(request.Status))
                throw new ValidationException(
                    "Hackathon status is required.");

            if (string.IsNullOrWhiteSpace(request.DeliveryMethod))
                throw new ValidationException(
                    "Delivery method is required.");

            if (string.IsNullOrWhiteSpace(request.RegistrationUrl) ||
                !Uri.TryCreate(request.RegistrationUrl, UriKind.Absolute, out var uri) ||
                (uri.Scheme != Uri.UriSchemeHttp &&
                 uri.Scheme != Uri.UriSchemeHttps))
            {
                throw new ValidationException(
                    "A valid registration URL is required.");
            }

            ValidateITFieldIds(request.ITFieldIds);
            ValidateTranslations(request.Translations);
        }


        private static void ValidateITFieldIds(List<Guid> itFieldIds)
        {
            if (itFieldIds == null || itFieldIds.Count == 0)
                throw new ValidationException(
                    "At least one ITField is required.");

            if (itFieldIds.Any(id => id == Guid.Empty))
                throw new ValidationException(
                    "Invalid ITField ID.");

            if (itFieldIds.Distinct().Count() != itFieldIds.Count)
                throw new ValidationException(
                    "Duplicate ITField IDs are not allowed.");
        }
        public static void ValidateUpdateHackathonRequest(UpdateHackathonDto request)
        {
            if (request is null)
                throw new ValidationException("Request cannot be null.");

            if (request.TeamSize.HasValue && request.TeamSize <= 0)
                throw new ValidationException("Team size must be greater than zero.");

            if (request.RegistrationUrl is not null &&
                (!Uri.TryCreate(request.RegistrationUrl, UriKind.Absolute, out var uri) ||
                 (uri.Scheme != Uri.UriSchemeHttp &&
                  uri.Scheme != Uri.UriSchemeHttps)))
            {
                throw new ValidationException("Invalid registration URL.");
            }

            if (request.ITFieldIds is not null)
                ValidateITFieldIds(request.ITFieldIds);

            if (request.Translations is not null)
                ValidateUpdateTranslations(request.Translations);
        }
        private static void ValidateUpdateTranslations(
             List<UpdateHackathonTranslationDto> translations)
        {
            if (translations.Any(t => t is null))
                throw new ValidationException("Translation data cannot be null.");

            var allowedLanguages = new HashSet<string> { "en", "ar", "fr" };

            var languageCodes = translations
                .Select(t => t.LanguageCode?.Trim().ToLowerInvariant())
                .ToList();

            if (languageCodes.Any(code =>
                string.IsNullOrWhiteSpace(code) || !allowedLanguages.Contains(code)))
            {
                throw new ValidationException("Only en, ar, and fr languages are allowed.");
            }

            if (languageCodes.Distinct().Count() != languageCodes.Count)
                throw new ValidationException("Translations must use distinct supported languages.");
        }

        public static void ValidateTranslations(
            List<CreateHackathonTranslationDto> translations)
        {
            if (translations == null || translations.Count == 0)
                throw new ValidationException(
                    "An English translation is required.");

            if (translations.Any(t => t == null))
                throw new ValidationException(
                    "Translation data cannot be null.");

            var allowedLanguages = new HashSet<string>
            {
                "en",
                "ar",
                "fr"
            };

            var languageCodes = translations
                .Select(t => t.LanguageCode?.Trim().ToLowerInvariant())
                .ToList();

            if (languageCodes.Any(code =>
                    string.IsNullOrWhiteSpace(code) ||
                    !allowedLanguages.Contains(code)))
            {
                throw new ValidationException(
                    "Only English (en), Arabic (ar), and French (fr) are allowed.");
            }

            if (!languageCodes.Contains("en") || languageCodes.Distinct().Count() != languageCodes.Count)
                throw new ValidationException(
                    "Translations must use distinct supported languages.");

            foreach (var translation in translations)
            {
                if (string.IsNullOrWhiteSpace(translation.Title))
                    throw new ValidationException(
                        "Translation title is required.");

                if (string.IsNullOrWhiteSpace(translation.Description))
                    throw new ValidationException(
                        "Translation description is required.");

                if (string.IsNullOrWhiteSpace(translation.Organizer))
                    throw new ValidationException(
                        "Translation organizer is required.");
            }
        }
    }
}