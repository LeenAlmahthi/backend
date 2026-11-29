
using System.ComponentModel.DataAnnotations;
using TrackUp.Api_.Application.DTOS;

namespace TrackUp.Api_.Application.validation.AuthValidation
{
    public class AuthValidateSignUpRequest
    {
        public bool ValidateSignUpRequest(SignUpRequest request)
        {
            if (request is null)
                return false;

            var context = new ValidationContext(request);
            var results = new List<ValidationResult>();

            return Validator.TryValidateObject(
                request,
                context,
                results,
                validateAllProperties: true);
        }
    }
}

