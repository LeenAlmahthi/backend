using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using NpgsqlTypes;
using TrackUp.Api_.Domain.Model;
using TrackUp.Api_.Infrastructure.Data;

namespace TrackUp.Api_.Deployment;

internal static class DatabaseBootstrap
{
    // The deployment path has no connection-string override. Its only target is Compose PostgreSQL.
    public static string ConnectionString(IConfiguration config) => new NpgsqlConnectionStringBuilder
    {
        Host = "db", Database = "trackup", Username = "trackup",
        Password = Required(config, "Deployment:DatabasePassword"), IncludeErrorDetail = false
    }.ConnectionString;

    private static string Required(IConfiguration config, string key) =>
        !string.IsNullOrWhiteSpace(config[key]) ? config[key]! : throw new InvalidOperationException($"Missing {key}.");

    public static async Task InitializeAsync(IServiceProvider services, string directory)
    {
        using var scope = services.CreateScope();
        var provider = scope.ServiceProvider;
        var db = provider.GetRequiredService<TrackUpDataContext>();
        var config = provider.GetRequiredService<IConfiguration>();
        await using var gate = new NpgsqlConnection(new NpgsqlConnectionStringBuilder(db.Database.GetConnectionString())
        {
            Pooling = false // Closing this dedicated session releases the bootstrap lock immediately.
        }.ConnectionString);
        await gate.OpenAsync();
        await using (var acquire = new NpgsqlCommand("SELECT pg_advisory_lock(72420741)", gate))
            await acquire.ExecuteNonQueryAsync();

        await using (var transaction = await db.Database.BeginTransactionAsync())
        {
            if (!await db.Database.SqlQueryRaw<bool>(
                """SELECT to_regclass('public.trackup_bootstrap') IS NOT NULL AS "Value" """).SingleAsync())
            {
                if (await db.Database.SqlQueryRaw<bool>(
                    """SELECT EXISTS (SELECT FROM pg_tables WHERE schemaname = 'public') AS "Value" """).SingleAsync())
                    throw new InvalidOperationException("Deployment bootstrap requires a fresh, dedicated database.");
                await db.Database.ExecuteSqlRawAsync(await File.ReadAllTextAsync(Path.Combine(directory, "baseline.sql")));
                await db.Database.ExecuteSqlRawAsync("CREATE TABLE trackup_bootstrap (step text PRIMARY KEY)");
            }
            await transaction.CommitAsync();
        }

        await db.Database.MigrateAsync();
        await using var seed = await db.Database.BeginTransactionAsync();
        if (await db.Database.SqlQueryRaw<bool>(
            """SELECT EXISTS (SELECT FROM trackup_bootstrap WHERE step = 'initial-content') AS "Value" """).SingleAsync())
            return;

        // These model indexes were omitted by the original Teams migration.
        await db.Database.ExecuteSqlRawAsync("""
            CREATE INDEX IF NOT EXISTS "IX_TeamITFields_ITFieldId" ON "TeamITFields" ("ITFieldId");
            CREATE INDEX IF NOT EXISTS "IX_TeamITFields_TeamId" ON "TeamITFields" ("TeamId");
            """);

        // Catalog files are curated build inputs. Table names below are fixed, never request input.
        string[] tables = ["it_fields", "courses", "course_translations", "Hackathons", "HackathonTranslations", "HackathonITFields"];
        foreach (var table in tables)
        {
            var json = await File.ReadAllTextAsync(Path.Combine(directory, "seed", table + ".json"));
            var rows = new NpgsqlParameter("rows", NpgsqlDbType.Jsonb) { Value = json };
            var sql = $"INSERT INTO \"{table}\" SELECT * FROM jsonb_populate_recordset(NULL::\"{table}\", @rows)";
            await db.Database.ExecuteSqlRawAsync(sql, rows);
        }

        var users = provider.GetRequiredService<UserManager<ApplicationUser>>();
        var roles = provider.GetRequiredService<RoleManager<IdentityRole>>();
        if (await users.Users.AnyAsync())
            throw new InvalidOperationException("Initial deployment provisioning requires an empty user table.");
        foreach (var role in new[] { "User", "Admin" })
            if (!await roles.RoleExistsAsync(role))
                Check(await roles.CreateAsync(new IdentityRole(role)));

        var email = Required(config, "TRACKUP_ADMIN_EMAIL").Trim();
        var admin = new ApplicationUser
        {
            Email = email, UserName = email, EmailConfirmed = true, AccountStatus = "active",
            FirstName = Required(config, "TRACKUP_ADMIN_FIRST_NAME"),
            LastName = Required(config, "TRACKUP_ADMIN_LAST_NAME")
        };
        Check(await users.CreateAsync(admin, Required(config, "TRACKUP_ADMIN_PASSWORD")));
        Check(await users.AddToRolesAsync(admin, ["User", "Admin"]));
        await db.Database.ExecuteSqlRawAsync("INSERT INTO trackup_bootstrap VALUES ('initial-content')");
        await seed.CommitAsync();
    }

    private static void Check(IdentityResult result)
    {
        if (!result.Succeeded)
            throw new InvalidOperationException("Identity bootstrap failed: " + string.Join(", ", result.Errors.Select(e => e.Code)));
    }
}
