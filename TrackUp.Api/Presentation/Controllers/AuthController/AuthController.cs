using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using TrackUp.Api_.Application.DTOS;
using TrackUp.Api_.Application.validation.AuthValidation;
using TrackUp.Api_.Infrastructure.IdentityAuth;
using TrackUp.Api_.Domain.Model;

namespace TrackUp.Api_.Presentation.Controllers.Auth
{
    [ApiController]
    [Route("Api/[Controller]")]
    public class AuthController : ControllerBase
    {

        private readonly SignUpResponse _SignUpResponse;
        private readonly AuthValidateSignUpRequest _AuthValidateSignUpRequest;
        private readonly AuthValidateGoogleSignUpRequest _AuthValidateGoogleSignUpRequest;
        private readonly IdentityAuth _IdentityAuth;
        private readonly EmailConfirmationService _EmailConfirmationService;
        private readonly UserManager<ApplicationUser> _userManager;
        public AuthController(
            AuthValidateSignUpRequest _authValidateSignUpRequest,
            AuthValidateGoogleSignUpRequest authValidateGoogleSignUpRequest,
            EmailConfirmationService emailConfirmationService,
            SignUpResponse signUpResponse,
            IdentityAuth identityAuth,
            UserManager<ApplicationUser> userManager)
        {
            _AuthValidateSignUpRequest = _authValidateSignUpRequest;
            _AuthValidateGoogleSignUpRequest = authValidateGoogleSignUpRequest;
            _SignUpResponse = signUpResponse;
            _IdentityAuth = identityAuth;
            _EmailConfirmationService = emailConfirmationService;
            _userManager = userManager;
        }

        [HttpPost("Register")]
        public async Task<ActionResult> Register(SignUpRequest request)
        {
            if (!_AuthValidateSignUpRequest.ValidateSignUpRequest(request))
                return BadRequest(_SignUpResponse.CustomResponse(400));

            IdentityResult result = await _IdentityAuth.RegisterUserAsync(request);

            if (!result.Succeeded)
            {
                if (result.Errors.Any(error =>
                    error.Code == "DuplicateEmail" ||
                    error.Code == "DuplicateUserName"))
                {
                    return Conflict(
                        _SignUpResponse.CustomResponse("EMAIL_ALREADY_EXISTS"));
                }

                var passwordErrors = result.Errors
                    .Where(error => error.Code.StartsWith("Password"))
                    .Select(error => error.Description)
                    .ToArray();

                if (passwordErrors.Length > 0)
                {
                    ModelState.AddModelError(
                        nameof(SignUpRequest.Password),
                        string.Join(" ", passwordErrors));

                    return ValidationProblem(ModelState);
                }

                return BadRequest(
                    _SignUpResponse.CustomResponse("INVALID_REQUEST"));
            }

            var emailResult =
                await _EmailConfirmationService.SendConfirmationEmailAsync(request.Email);

            if (emailResult.Succeeded)
                return Created(
                    string.Empty,
                    _SignUpResponse.CustomResponse("REGISTRATION_SUCCESS"));

            return Created(
                string.Empty,
                _SignUpResponse.CustomResponse("REGISTRATION_EMAIL_FAILED"));
        }

        [HttpPost("GoogleRegister")]
        public async Task<ActionResult> GoogleRegister(GoogleSignUpRequest request)
        {
            if (!_AuthValidateGoogleSignUpRequest.ValidateGoogleSignUpRequest(request))
                return BadRequest(_SignUpResponse.CustomResponse(400));

            var result = await _IdentityAuth.RegisterGoogleUserAsync(request);
            if (result.Status is GoogleSignUpStatus.InvalidToken or GoogleSignUpStatus.UnverifiedGoogleEmail)
                return BadRequest(_SignUpResponse.CustomResponse("GOOGLE_REGISTRATION_FAILED"));
            if (result.Status == GoogleSignUpStatus.AlreadyRegistered)
                return Conflict(_SignUpResponse.CustomResponse("GOOGLE_ACCOUNT_ALREADY_EXISTS"));
            if (result.Status == GoogleSignUpStatus.LinkedToExistingAccount)
                return Ok(_SignUpResponse.CustomResponse("GOOGLE_ACCOUNT_LINKED"));
            if (result.Status is GoogleSignUpStatus.MissingName or GoogleSignUpStatus.EmailVerificationRequired)
                return BadRequest(_SignUpResponse.CustomResponse("GOOGLE_REGISTRATION_FAILED"));
            if (result.Status != GoogleSignUpStatus.Created)
                return BadRequest(_SignUpResponse.CustomResponse("GOOGLE_REGISTRATION_FAILED"));
            return Created(string.Empty, _SignUpResponse.CustomResponse("GOOGLE_REGISTRATION_SUCCESS"));
        }

        [HttpPost("Login")]
        public async Task<IActionResult> Login(LoginRequest request)
        {
            var result = await _IdentityAuth.LoginAsync(request);
            return AuthResultResponse(result);
        }

        [HttpPost("GoogleLogin")]
        public async Task<IActionResult> GoogleLogin(GoogleSignUpRequest request)
        {
            if (!_AuthValidateGoogleSignUpRequest.ValidateGoogleSignUpRequest(request))
                return BadRequest(_SignUpResponse.CustomResponse(400));

            var deviceName = Request.Headers.UserAgent.ToString();

            var result = await _IdentityAuth.GoogleLoginAsync(request, deviceName);

            return AuthResultResponse(result);
        }

        [Authorize]
        [HttpGet("Me")]
        public async Task<IActionResult> Me()
        {
            var user = await _userManager.GetUserAsync(User);
            return user is null ? Unauthorized() : Ok(ToSessionUser(user));
        }

        [AllowAnonymous]
        [HttpPost("Session")]
        public async Task<IActionResult> Session()
        {
            // JwtBearer middleware has already checked a valid access-token cookie.
            if (User.Identity?.IsAuthenticated == true)
            {
                var user = await _userManager.GetUserAsync(User);
                if (user is not null)
                    return Ok(new { authenticated = true, user = ToSessionUser(user) });
            }

            // If the short-lived access token expired, resume via the refresh cookie.
            var refreshToken = Request.Cookies["refresh_token"];
            if (string.IsNullOrWhiteSpace(refreshToken))
            {
                if (Request.Cookies.ContainsKey("access_token"))
                    ClearAuthCookies();

                return Ok(new { authenticated = false, user = (object?)null });
            }

            var result = await _IdentityAuth.RefreshAsync(refreshToken);
            if (result.Status != AuthResultStatus.Success ||
                result.Tokens is null || result.User is null)
            {
                ClearAuthCookies();
                return Ok(new { authenticated = false, user = (object?)null });
            }

            SetAuthCookies(result.Tokens);
            return Ok(new { authenticated = true, user = ToSessionUser(result.User) });
        }

        [HttpPost("Refresh")]
        public async Task<IActionResult> Refresh()
        {
            var refreshToken = Request.Cookies["refresh_token"];

            if (string.IsNullOrWhiteSpace(refreshToken))
                return Unauthorized();

            var result = await _IdentityAuth.RefreshAsync(refreshToken);

            return AuthResultResponse(result);
        }
        [HttpPost("Logout")]
        public async Task<IActionResult> Logout()
        {
            var refreshToken = Request.Cookies["refresh_token"];

            if (!string.IsNullOrWhiteSpace(refreshToken))
                await _IdentityAuth.LogoutAsync(refreshToken);

            ClearAuthCookies();

            return NoContent();
        }
        // This endpoint let u login anther device remotly like a mobile device or a desktop app and revoke the session from the server side.
        [Authorize]
        [HttpPost("RevokeSession")]
        public async Task<IActionResult> RevokeSession(RevokeSessionRequest request)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)
                ?? User.FindFirstValue(System.IdentityModel.Tokens.Jwt.JwtRegisteredClaimNames.Sub);
            if (userId is null)
                return Unauthorized();

            var revoked = await _IdentityAuth.RevokeSessionAsync(userId, request.SessionId);
            return revoked ? NoContent() : NotFound();
        }

        [HttpPost("VerifyEmail")]
        public async Task<IActionResult> VerifyEmail(ConfirmEmailRequest request)
        {
            var result = await _IdentityAuth.ConfirmEmailAsync(request);
            if (!result)
                return BadRequest(_SignUpResponse.CustomResponse("VERIFICATION_FAILED"));
            return Ok(_SignUpResponse.CustomResponse("EMAIL_VERIFIED"));
        }

        [HttpPost("SendConfirmation")]
        public async Task<IActionResult> SendConfirmationEmail(
            [FromBody] string email)
        {
            var result =
                await _EmailConfirmationService.SendConfirmationEmailAsync(email);

            if (!result.Succeeded)
                return BadRequest(_SignUpResponse.CustomResponse(400));

            return Ok(_SignUpResponse.CustomResponse(200));
        }

        [HttpPost("ResendEmail")]
        public async Task<IActionResult> ResendConfirmationEmail(
            [FromBody] string email)
        {
            var result =
                await _IdentityAuth.ResendConfirmationEmailAsync(email);
            return Ok(_SignUpResponse.CustomResponse("VERIFICATION_EMAIL_REQUESTED"));
        }
        [HttpGet("test-500")]
        public IActionResult Test500()
        {
            throw new Exception("Test exception for Global Exception Handler");
        }

        private IActionResult AuthResultResponse(AuthResult result)
        {
            if (result.Status == AuthResultStatus.Success && result.Tokens is not null)
            {
                SetAuthCookies(result.Tokens);
                return Ok(new
                {
                    message = "Authentication successful"
                });
            }

            return result.Status switch
            {
                AuthResultStatus.EmailNotConfirmed =>
                    Unauthorized(new { code = "EMAIL_NOT_CONFIRMED" }),

                AuthResultStatus.LockedOut =>
                    Unauthorized(new { code = "ACCOUNT_LOCKED" }),

                AuthResultStatus.ExternalAccountOnly =>
                    Unauthorized(new { code = "EXTERNAL_ACCOUNT_ONLY" }),

                AuthResultStatus.InvalidRefreshToken =>
                    Unauthorized(new { code = "INVALID_REFRESH_TOKEN" }),

                _ => Unauthorized(new { code = "INVALID_CREDENTIALS" })
            };
        }
        private void SetAuthCookies(TokenResponse tokens)
        {
            Response.Cookies.Append(
                "access_token",
                tokens.AccessToken,
                new CookieOptions
                {
                    HttpOnly = true,
                    Secure = true,
                    SameSite = SameSiteMode.Lax,
                    Expires = DateTimeOffset.UtcNow.AddSeconds(tokens.ExpiresIn),
                    Path = "/"
                });

            Response.Cookies.Append(
                "refresh_token",
                tokens.RefreshToken,
                new CookieOptions
                {
                    HttpOnly = true,
                    Secure = true,
                    SameSite = SameSiteMode.Lax,
                    Expires = DateTimeOffset.UtcNow.AddDays(7),
                    Path = "/Api/Auth"
                });
        }

        private static object ToSessionUser(ApplicationUser user) => new
        {
            id = user.Id,
            firstName = user.FirstName,
            lastName = user.LastName,
            email = user.Email ?? string.Empty
        };

        private void ClearAuthCookies()
        {
            Response.Cookies.Delete("access_token", new CookieOptions
            {
                HttpOnly = true,
                Secure = true,
                SameSite = SameSiteMode.Lax,
                Path = "/"
            });

            Response.Cookies.Delete("refresh_token", new CookieOptions
            {
                HttpOnly = true,
                Secure = true,
                SameSite = SameSiteMode.Lax,
                Path = "/Api/Auth"
            });
        }
    }
}
