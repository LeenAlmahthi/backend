
using System.ComponentModel.DataAnnotations;
using System.Text.RegularExpressions;

namespace TrackUp.Api_.Application.DTOS
{
    public class SignUpRequest : IValidatableObject
    {
        public string FirstName { get; set; } = string.Empty;
        public string LastName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty;
        public string ConfirmPassword { get; set; } = string.Empty;
        public bool Terms { get; set; }

        public IEnumerable<ValidationResult> Validate(
            ValidationContext validationContext)
        {
            if (string.IsNullOrWhiteSpace(FirstName))
            {
                yield return new ValidationResult(
                    "First name is required.",
                    new[] { nameof(FirstName) });
            }
            else if (FirstName.Trim().Length > 80)
            {
                yield return new ValidationResult(
                    "First name must not exceed 80 characters.",
                    new[] { nameof(FirstName) });
            }

            if (string.IsNullOrWhiteSpace(LastName))
            {
                yield return new ValidationResult(
                    "Last name is required.",
                    new[] { nameof(LastName) });
            }
            else if (LastName.Trim().Length > 80)
            {
                yield return new ValidationResult(
                    "Last name must not exceed 80 characters.",
                    new[] { nameof(LastName) });
            }

            if (string.IsNullOrWhiteSpace(Email) ||
                !new EmailAddressAttribute().IsValid(Email))
            {
                yield return new ValidationResult(
                    "Enter a valid email address.",
                    new[] { nameof(Email) });
            }
            else if (Email.Length > 254)
            {
                yield return new ValidationResult(
                    "Email address is too long.",
                    new[] { nameof(Email) });
            }

            if (Password.Length < 8)
            {
                yield return new ValidationResult(
                    "Password must contain at least 8 characters.",
                    new[] { nameof(Password) });
            }

            if (Password.Length > 64)
            {
                yield return new ValidationResult(
                    "Password must not exceed 64 characters.",
                    new[] { nameof(Password) });
            }

            if (!Regex.IsMatch(Password, "[A-Z]"))
            {
                yield return new ValidationResult(
                    "Include at least one uppercase Latin letter.",
                    new[] { nameof(Password) });
            }

            if (!Regex.IsMatch(Password, "[a-z]"))
            {
                yield return new ValidationResult(
                    "Include at least one lowercase Latin letter.",
                    new[] { nameof(Password) });
            }

            if (!Regex.IsMatch(Password, "[0-9]"))
            {
                yield return new ValidationResult(
                    "Include at least one digit (0–9).",
                    new[] { nameof(Password) });
            }

            if (!Regex.IsMatch(Password, @"[\p{P}\p{S}]"))
            {
                yield return new ValidationResult(
                    "Include at least one symbol or punctuation mark.",
                    new[] { nameof(Password) });
            }

            if (string.IsNullOrEmpty(ConfirmPassword))
            {
                yield return new ValidationResult(
                    "Please confirm your password.",
                    new[] { nameof(ConfirmPassword) });
            }
            else if (Password != ConfirmPassword)
            {
                yield return new ValidationResult(
                    "Passwords do not match.",
                    new[] { nameof(ConfirmPassword) });
            }

            if (!Terms)
            {
                yield return new ValidationResult(
                    "You must agree to the Terms and Privacy Policy.",
                    new[] { nameof(Terms) });
            }
        }
    }
}
