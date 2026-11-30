// using Microsoft.AspNetCore.Identity;
// using Resend;
// using System.Net.Mail;
// using System.Security.Cryptography;
// using System.Text;
// using System.Net;
// using TrackUp.Api_.Application.Interfaces;
// using TrackUp.Api_.Domain.Model;

// namespace TrackUp.Api_.Infrastructure.IdentityAuth;

// public class EmailConfirmationService(
//     UserManager<ApplicationUser> userManager,
//     IResend resend,
//     IConfiguration configuration,
//     IWebHostEnvironment environment) : IEmailService
// {
//     private readonly UserManager<ApplicationUser> _userManager = userManager;
//     private readonly IResend _resend = resend;
//     private readonly IConfiguration _configuration = configuration;
//     private readonly IWebHostEnvironment _environment = environment;

//     private const int TokenExpirationHours = 24;

//     public async Task<IdentityResult> SendConfirmationEmailAsync(string email)
//     {
//         var user = await _userManager.FindByEmailAsync(email);

//         if (user is null || user.EmailConfirmed)
//             return IdentityResult.Failed();

//         var token = await _userManager.GenerateEmailConfirmationTokenAsync(user);
//         Console.WriteLine($"\n\n\n\n\n\nGenerated token: {token}\n\n\n\n\n"); // Debugging line
//         if (string.IsNullOrEmpty(token))
//             return IdentityResult.Failed();
//         user.EmailConfirmationTokenHash = HashToken(token);
//         user.EmailConfirmationTokenExpiresAt = DateTime.UtcNow.AddHours(TokenExpirationHours);

//         var saveResult = await _userManager.UpdateAsync(user);

//         if (!saveResult.Succeeded)
//             return IdentityResult.Failed();

//         try
//         {
//             await BuildAndSendConfirmationEmailAsync(email, token);
//         }
//         catch
//         {
//             Console.WriteLine($"\n\n\n\n\n\nFAILES IN SEND THE EMAIL\n\n\n\n\n"); // Debugging line
//             await InvalidateConfirmationTokenAsync(user);
//             return IdentityResult.Failed();
//         }

//         user.LastConfirmationEmailSentAt = DateTime.UtcNow;

//         var updateResult = await _userManager.UpdateAsync(user);

//         return updateResult.Succeeded
//             ? IdentityResult.Success
//             : IdentityResult.Failed();
//     }

//     private async Task BuildAndSendConfirmationEmailAsync(string email,string token)
//     {
//         if (!MailAddress.TryCreate(email, out _))
//             throw new ArgumentException("Invalid email address.", nameof(email));

//         var frontendUrl = _configuration["Frontend:BaseUrl"];

//         if (string.IsNullOrWhiteSpace(frontendUrl))
//             throw new InvalidOperationException("Frontend:BaseUrl configuration is missing.");

//         var confirmationUrl =
//             $"{frontendUrl.TrimEnd('/')}/confirm-email" +
//             $"?email={Uri.EscapeDataString(email)}" +
//             $"&token={Uri.EscapeDataString(token)}";

//         var templatePath = Path.Combine(
//             _environment.ContentRootPath,
//             "EmailTemplates",
//             "ConfirmEmail.html");

//         var htmlBody = await File.ReadAllTextAsync(templatePath);

//         htmlBody = htmlBody
//             .Replace("{{Email}}", WebUtility.HtmlEncode(email.Split('@')[0]))
//             .Replace("{{ConfirmationUrl}}", WebUtility.HtmlEncode(confirmationUrl));
//         await SendEmailAsync(email, "Confirm your email", htmlBody);
//     }

//     public async Task SendEmailAsync(
//         string to,
//         string subject,
//         string htmlBody)
//     {
//         var fromEmail =
//             _configuration["Resend:FromEmail"] ?? "noreply@trackup.tech";

//         var fromName = _configuration["Resend:FromName"] ?? "TrackUp";

//         var message = new EmailMessage
//         {
//             From = $"{fromName} <{fromEmail}>",
//             Subject = subject,
//             HtmlBody = htmlBody
//         };

//         message.To.Add(to);

//         await _resend.EmailSendAsync(message);
//     }

//     public async Task InvalidateConfirmationTokenAsync(ApplicationUser user)
//     {
//         user.EmailConfirmationTokenHash = null;
//         user.EmailConfirmationTokenExpiresAt = null;

//         await _userManager.UpdateAsync(user);
//     }

//     public string HashToken(string token)
//     {
//         var tokenBytes = Encoding.UTF8.GetBytes(token);
//         var hashBytes = SHA256.HashData(tokenBytes);

//         return Convert.ToHexString(hashBytes);
//     }
// }

using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;
using Resend;
using System.Net.Mail;
using System.Security.Cryptography;
using System.Text;
using System.Net;
using TrackUp.Api_.Application.Interfaces;
using TrackUp.Api_.Domain.Model;

namespace TrackUp.Api_.Infrastructure.IdentityAuth;

public class EmailConfirmationService(
    UserManager<ApplicationUser> userManager,
    IResend resend,
    IConfiguration configuration,
    IWebHostEnvironment environment,
    ILogger<EmailConfirmationService> logger) : IEmailService
{
    private readonly UserManager<ApplicationUser> _userManager = userManager;
    private readonly IResend _resend = resend;
    private readonly IConfiguration _configuration = configuration;
    private readonly IWebHostEnvironment _environment = environment;
    private readonly ILogger<EmailConfirmationService> _logger = logger;

    private const int TokenExpirationHours = 24;

    public async Task<IdentityResult> SendConfirmationEmailAsync(string email)
    {
        _logger.LogInformation("========== EMAIL CONFIRMATION STARTED ==========");

        try
        {
            _logger.LogInformation("Searching for user.");

            var user = await _userManager.FindByEmailAsync(email);

            if (user is null)
            {
                _logger.LogWarning("User was not found.");
                return IdentityResult.Failed();
            }

            if (user.EmailConfirmed)
            {
                _logger.LogWarning("User email is already confirmed.");
                return IdentityResult.Failed();
            }

            _logger.LogInformation("Generating email confirmation token.");

            var token = await _userManager.GenerateEmailConfirmationTokenAsync(user);

            if (string.IsNullOrEmpty(token))
            {
                throw new InvalidOperationException(
                    "Generated confirmation token is empty.");
            }

            user.EmailConfirmationTokenHash = HashToken(token);
            user.EmailConfirmationTokenExpiresAt =
                DateTime.UtcNow.AddHours(TokenExpirationHours);

            _logger.LogInformation("Saving confirmation token to database.");

            var saveResult = await _userManager.UpdateAsync(user);

            if (!saveResult.Succeeded)
            {
                var errors = string.Join(
                    "; ",
                    saveResult.Errors.Select(e => e.Description));

                throw new InvalidOperationException(
                    $"Failed to save confirmation token: {errors}");
            }

            _logger.LogInformation(
                "Confirmation token saved. Starting email generation.");

            await BuildAndSendConfirmationEmailAsync(email, token);

            _logger.LogInformation(
                "Email successfully submitted to Resend.");

            user.LastConfirmationEmailSentAt = DateTime.UtcNow;

            var updateResult = await _userManager.UpdateAsync(user);

            if (!updateResult.Succeeded)
            {
                var errors = string.Join(
                    "; ",
                    updateResult.Errors.Select(e => e.Description));

                throw new InvalidOperationException(
                    $"Failed to update LastConfirmationEmailSentAt: {errors}");
            }

            _logger.LogInformation(
                "========== EMAIL CONFIRMATION COMPLETED ==========");

            return IdentityResult.Success;
        }
        catch (Exception ex)
        {
            _logger.LogError(
                ex,
                """
                ========== EMAIL CONFIRMATION FAILED ==========
                Exception Type: {ExceptionType}
                Error Message: {ErrorMessage}
                Inner Exception: {InnerException}
                Stack Trace: {StackTrace}
                ===============================================
                """,
                ex.GetType().FullName,
                ex.Message,
                ex.InnerException?.ToString() ?? "No inner exception",
                ex.StackTrace);

            var user = await _userManager.FindByEmailAsync(email);

            if (user is not null)
            {
                try
                {
                    await InvalidateConfirmationTokenAsync(user);

                    _logger.LogInformation(
                        "Confirmation token invalidated after failure.");
                }
                catch (Exception invalidationException)
                {
                    _logger.LogError(
                        invalidationException,
                        "Failed to invalidate confirmation token.");
                }
            }

            return IdentityResult.Failed(
                new IdentityError
                {
                    Description = "Failed to send confirmation email."
                });
        }
    }

    private async Task BuildAndSendConfirmationEmailAsync(
        string email,
        string token)
    {
        _logger.LogInformation("Validating recipient email.");

        if (!MailAddress.TryCreate(email, out _))
            throw new ArgumentException("Invalid email address.");

        _logger.LogInformation("Loading frontend configuration.");

        var frontendUrl = _configuration["Frontend:BaseUrl"];

        if (string.IsNullOrWhiteSpace(frontendUrl))
            throw new InvalidOperationException(
                "Frontend:BaseUrl configuration is missing.");

        var confirmationUrl =
            $"{frontendUrl.TrimEnd('/')}/confirm-email" +
            $"?email={Uri.EscapeDataString(email)}" +
            $"&token={Uri.EscapeDataString(token)}";

        var templatePath = Path.Combine(
            _environment.ContentRootPath,
            "EmailTemplates",
            "ConfirmEmail.html");

        _logger.LogInformation(
            "Checking email template path: {TemplatePath}",
            templatePath);

        if (!File.Exists(templatePath))
        {
            throw new FileNotFoundException(
                "Confirmation email template was not found.",
                templatePath);
        }

        _logger.LogInformation("Reading email HTML template.");
        _logger.LogInformation(
    "ContentRootPath: {Root}",
    _environment.ContentRootPath);

_logger.LogInformation(
    "Template full path: {Path}",
    templatePath);

_logger.LogInformation(
    "Template exists: {Exists}",
    File.Exists(templatePath));

        var htmlBody = await File.ReadAllTextAsync(templatePath);

        htmlBody = htmlBody
            .Replace(
                "{{Email}}",
                WebUtility.HtmlEncode(email.Split('@')[0]))
            .Replace(
                "{{ConfirmationUrl}}",
                WebUtility.HtmlEncode(confirmationUrl));

        _logger.LogInformation(
            "Email template prepared successfully.");

        await SendEmailAsync(
            email,
            "Confirm your email",
            htmlBody);
    }

    public async Task SendEmailAsync(
        string to,
        string subject,
        string htmlBody)
    {
        _logger.LogInformation("Preparing Resend API request.");

        var fromEmail = _configuration["Resend:FromEmail"];
        var fromName = _configuration["Resend:FromName"] ?? "TrackUp";
        var apiKey = _configuration["Resend:ApiKey"];

        if (string.IsNullOrWhiteSpace(apiKey))
            throw new InvalidOperationException(
                "Resend:ApiKey configuration is missing.");

        if (string.IsNullOrWhiteSpace(fromEmail))
            throw new InvalidOperationException(
                "Resend:FromEmail configuration is missing.");

        var message = new EmailMessage
        {
            From = $"{fromName} <{fromEmail}>",
            Subject = subject,
            HtmlBody = htmlBody
        };

        message.To.Add(to);

        _logger.LogInformation(
            "Calling Resend API. Sender: {Sender}, Subject: {Subject}",
            message.From,
            subject);

        try
        {
            var response = await _resend.EmailSendAsync(message);

            _logger.LogInformation(
                "Resend API request completed successfully. Response: {@Response}",
                response);
        }
        catch (Exception ex)
        {
            _logger.LogError(
                ex,
                """
                ========== RESEND API REQUEST FAILED ==========
                Exception Type: {ExceptionType}
                Error Message: {ErrorMessage}
                Inner Exception: {InnerException}
                Stack Trace: {StackTrace}
                ===============================================
                """,
                ex.GetType().FullName,
                ex.Message,
                ex.InnerException?.ToString() ?? "No inner exception",
                ex.StackTrace);

            throw;
        }
    }

    public async Task InvalidateConfirmationTokenAsync(
        ApplicationUser user)
    {
        user.EmailConfirmationTokenHash = null;
        user.EmailConfirmationTokenExpiresAt = null;

        await _userManager.UpdateAsync(user);
    }

    public string HashToken(string token)
    {
        var tokenBytes = Encoding.UTF8.GetBytes(token);
        var hashBytes = SHA256.HashData(tokenBytes);

        return Convert.ToHexString(hashBytes);
    }
}
