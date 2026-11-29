using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using TrackUp.Api_.Domain.Model;
using TrackUp.Api_.Domain.Model.Courses;
using TrackUp.Api_.Infrastructure.Data;

namespace TrackUp.Api_.Infrastructure.Courses;

public static class CourseApiKeyCommand
{
    public static async Task<int> RunAsync(string[] args, IConfiguration configuration)
    {
        var commandServices = new ServiceCollection();
        commandServices.AddLogging();
        commandServices.AddDbContext<TrackUpDataContext>(options =>
            options.UseNpgsql(configuration.GetConnectionString("DefaultConnection")));
        commandServices.AddIdentityCore<ApplicationUser>().AddRoles<IdentityRole>()
            .AddEntityFrameworkStores<TrackUpDataContext>();
        using var provider = commandServices.BuildServiceProvider();
        using var scope = provider.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<TrackUpDataContext>();
        switch (args[0])
        {
            case "provision-course-api-key":
                return await ProvisionKeyAsync(args, db);
            case "revoke-course-api-key":
                return await RevokeKeyAsync(args, db);
            default:
                return 1;
        }
    }
    private static async Task<int> ProvisionKeyAsync(string[] args, TrackUpDataContext db)
    {
        var label = Environment.GetEnvironmentVariable("TRACKUP_API_KEY_LABEL");
        var accessScope = Environment.GetEnvironmentVariable("TRACKUP_API_KEY_SCOPE");
        if (string.IsNullOrWhiteSpace(label) || accessScope is not ("read" or "management"))
        {
            Console.Error.WriteLine("Set TRACKUP_API_KEY_LABEL and TRACKUP_API_KEY_SCOPE (read or management).");
            return 2;
        }
        var prefix = "tu" + Convert.ToHexString(RandomNumberGenerator.GetBytes(5)).ToLowerInvariant();
        var secret = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32)).TrimEnd('=').Replace('+', '-').Replace('/', '_');
        var apiKey = prefix + "." + secret;
        var actorEmail = Environment.GetEnvironmentVariable("TRACKUP_API_KEY_CREATED_BY_EMAIL");
        string? actorId = null;
        if (!string.IsNullOrWhiteSpace(actorEmail))
            actorId = await db.Users.Where(u => u.Email == actorEmail).Select(u => u.Id).FirstOrDefaultAsync();
        db.ApiKeys.Add(new ApiKey
        {
            Id = Guid.NewGuid(), Label = label.Trim(), KeyPrefix = prefix,
            KeyHash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(apiKey))),
            AccessScope = accessScope, CreatedAt = DateTimeOffset.UtcNow, CreatedBy = actorId
        });
        await db.SaveChangesAsync();
        Console.WriteLine($"API key (shown once): {apiKey}");
        return 0;
    }

    private static async Task<int> RevokeKeyAsync(string[] args, TrackUpDataContext db)
    {
        if (args.Length < 2) { Console.Error.WriteLine("Provide the API key prefix to revoke."); return 2; }
        var key = await db.ApiKeys.FirstOrDefaultAsync(k => k.KeyPrefix == args[1] && k.RevokedAt == null);
        if (key is null) { Console.Error.WriteLine("Active API key prefix was not found."); return 3; }
        key.RevokedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync();
        Console.WriteLine("API key revoked.");
        return 0;
    }
}
