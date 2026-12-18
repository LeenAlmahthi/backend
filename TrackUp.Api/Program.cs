using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using Resend;
using System.IdentityModel.Tokens.Jwt;
using TrackUp.Api_.Application.Interfaces.Admin;
using TrackUp.Api_.Infrastructure.Admin;
using System.Security.Claims;
using System.Text;
using TrackUp.Api_.Application.DTOS;
using TrackUp.Api_.Application.Interfaces;
using TrackUp.Api_.Application.Interfaces.Chat;
using TrackUp.Api_.Application.Interfaces.Connections;
using TrackUp.Api_.Application.Interfaces.Course;
using TrackUp.Api_.Application.Interfaces.Hackathon;
using TrackUp.Api_.Application.Interfaces.Profile;
using TrackUp.Api_.Application.Options;
using TrackUp.Api_.Application.Services.Chat;
using TrackUp.Api_.Application.validation.AuthValidation;
using TrackUp.Api_.Common.Exceptions;
using TrackUp.Api_.Domain.Model;
using TrackUp.Api_.Infrastructure.Connections;
using TrackUp.Api_.Infrastructure.Courses;
using TrackUp.Api_.Infrastructure.Data;
using TrackUp.Api_.Infrastructure.Hackathon;
using TrackUp.Api_.Infrastructure.Identity;
using TrackUp.Api_.Infrastructure.IdentityAuth;
using TrackUp.Api_.Infrastructure.Presence;
using TrackUp.Api_.Infrastructure.Profile;
using TrackUp.Api_.Infrastructure.Services.Chat;
using TrackUp.Api_.Presentation.Hubs;

using Microsoft.AspNetCore.DataProtection;
using TrackUp.Api_.Deployment;

var builder = WebApplication.CreateBuilder(args);

var deployment = builder.Environment.IsEnvironment("Deployment");

builder.Services.AddControllers();

builder.Services.AddCors(options =>
{
    options.AddPolicy("Frontend", policy =>
    {
        if (deployment)
        {
            policy.WithOrigins(builder.Configuration["Frontend:BaseUrl"]!).AllowAnyHeader().AllowAnyMethod().AllowCredentials();
            return;
        }
        policy.WithOrigins(
                   "http://localhost:5173",
                "https://trackup.tech",
                "https://www.trackup.tech",
                "https://trackup-roo9.onrender.com/"
            ) 
            .AllowAnyHeader()
            .AllowAnyMethod()
            .AllowCredentials();
    });
});

// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddSwaggerGen();

// Connect EF Core to PostgreSQL
builder.Services.AddDbContext<TrackUpDataContext>(options =>
    options.UseNpgsql(
        deployment ? DatabaseBootstrap.ConnectionString(builder.Configuration) : builder.Configuration.GetConnectionString("DefaultConnection")
    ));
if (args.Length > 0)
{
    switch (args[0])
    {
        case "setup-admin":
            return await IdentitySetupAdmin.RunAsync(builder.Configuration);

        case "provision-course-api-key":
        case "revoke-course-api-key":
            return await CourseApiKeyCommand.RunAsync(args, builder.Configuration);
    }
}
builder.Services.Configure<DataProtectionTokenProviderOptions>(options =>
{
    options.TokenLifespan = TimeSpan.FromHours(24);
});
var resendApiKey = builder.Configuration["Resend:ApiKey"];
//IConfiguration
//Reads your settings
//It retrieves the API key and sender information from configuration sources such as User Secrets.

if (deployment)
{
    if (builder.Configuration["Deployment:EmailMode"] is not ("pickup" or "resend"))
        throw new InvalidOperationException("Set EMAIL_MODE to pickup or resend.");
    if (builder.Configuration["Deployment:EmailMode"] == "resend" && string.IsNullOrWhiteSpace(builder.Configuration["Resend:FromEmail"]))
        throw new InvalidOperationException("Set RESEND_FROM_EMAIL to an authorized sender.");
    if (Encoding.UTF8.GetByteCount(builder.Configuration["Jwt:SecretKey"] ?? "") < 32)
        throw new InvalidOperationException("Set JWT_SECRET to at least 32 random bytes.");
    builder.Services.AddDataProtection().SetApplicationName(builder.Configuration["Deployment:KeyScope"] ?? "TrackUp-Local")
        .PersistKeysToFileSystem(new DirectoryInfo(Path.Combine(builder.Environment.ContentRootPath, "identity-keys")));
}
var pickup = deployment && builder.Configuration["Deployment:EmailMode"] == "pickup";
if (!pickup && string.IsNullOrWhiteSpace(resendApiKey))
{
    throw new InvalidOperationException(
        "Resend API key is missing from configuration.");
}

if (!pickup) builder.Services.AddResend(options =>
{
    options.ApiToken = resendApiKey!;
});

builder.Services.Configure<GoogleAuthOptions>(
    builder.Configuration.GetSection(GoogleAuthOptions.SectionName));
builder.Services.Configure<JwtOptions>(
    builder.Configuration.GetSection(JwtOptions.SectionName));
builder.Services.AddScoped<AuthValidateSignUpRequest>();
builder.Services.AddScoped<AuthValidateGoogleSignUpRequest>();
builder.Services.AddScoped<SignUpResponse>();
builder.Services.AddScoped<IGoogleIdTokenVerifier, GoogleIdTokenVerifier>();
builder.Services.AddScoped<ITokenService, TokenService>();
builder.Services.AddScoped<IdentityAuth>();
builder.Services.AddScoped<IAdminUserService, AdminUserService>();
builder.Services.AddScoped<ITeamsService, TeamsService>();
builder.Services.AddScoped<EmailConfirmationService>();
builder.Services.AddScoped<ApiKeyFilter>();
builder.Services.AddScoped<ActiveVerifiedUserFilter>();
builder.Services.AddScoped<AdminRoleFilter>();
builder.Services.AddScoped<ITeamJoinRequestService,TeamJoinRequestService>();
builder.Services.AddScoped<ISavedHackathonService,SavedHackathonService>();
builder.Services.AddSingleton<ApiKeyRateLimit>();
builder.Services.AddScoped<HackathonManagementServiceHelper>();
builder.Services.AddScoped<IMyRequestService, MyRequestService>();
builder.Services.AddScoped<ICourseCatalogService, CourseCatalogService>();
builder.Services.AddScoped<ICourseManagementService, CourseManagementService>();
builder.Services.AddScoped<IITFieldService, TFieldsService>();
builder.Services.AddScoped<IQuestionService, QuestionService>();
builder.Services.AddScoped<IAnswerService, AnswerService>();
builder.Services.AddScoped<IPublicHackathonService, PublicHackathonService>();
builder.Services.AddScoped<IHackathonManagementService, HackathonManagementService>();
builder.Services.AddScoped<IMediaUploadService, MediaUploadService>();
builder.Services.AddScoped<IProfileService, ProfileService>();
builder.Services.AddScoped<IMessageService, MessageService>();
builder.Services.AddScoped<IConversationService, ConversationService>();
builder.Services.AddScoped<IConnectionService, ConnectionService>();
builder.Services.AddScoped<IMediaStorage, LocalMediaStorage>();
builder.Services.AddIdentity<ApplicationUser, IdentityRole>(options =>
{
    options.User.RequireUniqueEmail = true;
    options.Password.RequiredLength = 8;
    options.Password.RequireUppercase = false;
    options.Password.RequireLowercase = false;
    options.Password.RequireDigit = false;
    options.Password.RequireNonAlphanumeric = false;
    options.Password.RequiredUniqueChars = 1;
    options.Lockout.AllowedForNewUsers = true;
    options.Lockout.MaxFailedAccessAttempts = 5;
    options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
})
    .AddEntityFrameworkStores<TrackUpDataContext>()
    .AddDefaultTokenProviders();

var jwtOptions = builder.Configuration.GetSection(JwtOptions.SectionName).Get<JwtOptions>() ?? new JwtOptions();
if (string.IsNullOrWhiteSpace(jwtOptions.SecretKey))
    throw new InvalidOperationException("Jwt:SecretKey is missing from configuration.");
builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
})
.AddJwtBearer(options =>
{
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuer = true,
        ValidIssuer = jwtOptions.Issuer,
        ValidateAudience = true,
        ValidAudience = jwtOptions.Audience,
        ValidateIssuerSigningKey = true,
        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtOptions.SecretKey)),
        ValidateLifetime = true,
        ClockSkew = TimeSpan.Zero,
        NameClaimType = ClaimTypes.NameIdentifier,
        RoleClaimType = ClaimTypes.Role
    };
    options.Events = new JwtBearerEvents
    {
        OnMessageReceived = context =>
        {
            // Prefer the existing access-token cookie used by the API.
            var isChatHubRequest = context.HttpContext.Request.Path.StartsWithSegments("/hubs/chat");
            var token = isChatHubRequest
                ? context.Request.Query["access_token"].FirstOrDefault()
                : null;

            // The API also supports the existing HttpOnly access-token cookie.
            if (string.IsNullOrWhiteSpace(token))
                token = context.Request.Cookies["access_token"];

            context.Token = token;
            return Task.CompletedTask;
        },
        OnTokenValidated = async context =>
        {
            var userId = context.Principal?.FindFirstValue(JwtRegisteredClaimNames.Sub)
                ?? context.Principal?.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrWhiteSpace(userId))
            {
                context.Fail("Missing user identity.");
                return;
            }

            var userManager = context.HttpContext.RequestServices.GetRequiredService<UserManager<ApplicationUser>>();
            var user = await userManager.FindByIdAsync(userId);
            if (user is null || !user.EmailConfirmed || user.AccountStatus != "active")
            {
                context.Fail("Account is unavailable or not eligible to use protected features.");
                return;
            }

            var roles = await userManager.GetRolesAsync(user);
            var identity = context.Principal?.Identity as ClaimsIdentity;
            if (identity is null)
            {
                context.Fail("Invalid user identity.");
                return;
            }

            foreach (var role in roles)
            {
                identity.AddClaim(new Claim(ClaimTypes.Role, role));
            }
            // The access token is tied to the same device session as its refresh token.
            // Revoking or expiring that session invalidates subsequent API and Hub handshakes.
            var sessionIdValue = context.Principal?.FindFirst("sid")?.Value;
            if (!int.TryParse(sessionIdValue, out var sessionId))
            {
                context.Fail("Missing or invalid session identifier.");
                return;
            }

            var dataContext = context.HttpContext.RequestServices.GetRequiredService<TrackUpDataContext>();
            var sessionIsActive = await dataContext.RefreshTokens.AnyAsync(session =>
                session.Id == sessionId &&
                session.UserId == userId &&
                session.RevokedAt == null &&
                session.ExpiresAt > DateTime.UtcNow);

            if (!sessionIsActive)
                context.Fail("The login session is expired or revoked.");
        }
    };
});
builder.Services.AddAuthorization();

// Global Exception Handling
builder.Services.AddSignalR();
builder.Services.AddSingleton<PresenceTracker>();
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
builder.Services.AddProblemDetails();
// This registers providers that generate and validate tokens for specific Identity operations, such as:
//-Password reset.
//- Email confirmation.
//- Changing an email address.
//- Two-factor authentication, where applicable.

var app = builder.Build();

app.UseExceptionHandler();
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

if (deployment)
{
    var origin = new Uri(builder.Configuration["Frontend:BaseUrl"]!);
    if (origin.Scheme != "https" || !origin.IsLoopback)
        throw new InvalidOperationException("Deployment requires an HTTPS loopback frontend origin.");
    // Only Nginx is published. Use the configured TLS origin for generated media URLs.
    app.Use(async (context, next) =>
    {
        context.Request.Scheme = origin.Scheme;
        context.Request.Host = HostString.FromUriComponent(origin);
        await next();
    });
    await DatabaseBootstrap.InitializeAsync(app.Services, Path.Combine(app.Environment.ContentRootPath, "bootstrap-data"));
    app.MapGet("/healthz", async (TrackUpDataContext db) =>
        await db.Database.CanConnectAsync() ? Results.Ok() : Results.StatusCode(503));
}
else
{
    app.UseHttpsRedirection();
}

app.UseStaticFiles(new StaticFileOptions
{
    OnPrepareResponse = context =>
    {
        if (context.Context.Request.Path.StartsWithSegments("/media"))
            context.Context.Response.Headers["Cache-Control"] = "public,max-age=604800,immutable";
    }
});

app.UseCors("Frontend");

app.UseAuthentication();
app.UseAuthorization();


app.MapControllers();
app.MapHub<ChatHub>("/hubs/chat", options => options.CloseOnAuthenticationExpiration = true);

app.Run();
return 0;
