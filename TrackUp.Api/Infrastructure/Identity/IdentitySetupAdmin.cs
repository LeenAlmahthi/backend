using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using TrackUp.Api_.Domain.Model;
using TrackUp.Api_.Infrastructure.Data;


namespace TrackUp.Api_.Infrastructure.Identity
{
    public static class IdentitySetupAdmin
    {
        public static async Task<int> RunAsync(IConfiguration configuration)
        {
            var services = new ServiceCollection();

            services.AddLogging();

            services.AddDbContext<TrackUpDataContext>(options =>
                options.UseNpgsql(
                    configuration.GetConnectionString("DefaultConnection")));

            services.AddIdentityCore<ApplicationUser>()
                .AddRoles<IdentityRole>()
                .AddEntityFrameworkStores<TrackUpDataContext>();

            using var provider = services.BuildServiceProvider();
            using var scope = provider.CreateScope();

            var serviceProvider = scope.ServiceProvider;

            var roleManager =
                serviceProvider.GetRequiredService<RoleManager<IdentityRole>>();

            var userManager =
                serviceProvider.GetRequiredService<UserManager<ApplicationUser>>();

            return await SetupAdminAsync(roleManager, userManager);
        }

        private static async Task<int> SetupAdminAsync(
            RoleManager<IdentityRole> roleManager,
            UserManager<ApplicationUser> userManager)
        {
            var email = Environment.GetEnvironmentVariable("TRACKUP_ADMIN_EMAIL");
            var password = Environment.GetEnvironmentVariable("TRACKUP_ADMIN_PASSWORD");
            var firstName = Environment.GetEnvironmentVariable("TRACKUP_ADMIN_FIRST_NAME");
            var lastName = Environment.GetEnvironmentVariable("TRACKUP_ADMIN_LAST_NAME");

            if (new[] { email, password, firstName, lastName }
                .Any(string.IsNullOrWhiteSpace))
            {
                Console.Error.WriteLine(
                    "Set TRACKUP_ADMIN_EMAIL, TRACKUP_ADMIN_PASSWORD, " +
                    "TRACKUP_ADMIN_FIRST_NAME, and TRACKUP_ADMIN_LAST_NAME.");

                return 2;
            }

            foreach (var role in new[] { "User", "Admin" })
            {
                if (!await roleManager.RoleExistsAsync(role))
                {
                    var result = await roleManager.CreateAsync(
                        new IdentityRole(role));

                    if (!result.Succeeded)
                    {
                        Console.Error.WriteLine(
                            string.Join("; ", result.Errors.Select(e => e.Description)));

                        return 3;
                    }
                }
            }

            var user = await userManager.FindByEmailAsync(email!);

            if (user is not null &&
                (!user.EmailConfirmed || user.AccountStatus != "active"))
            {
                Console.Error.WriteLine(
                    "The configured administrator account must be active and email-verified.");

                return 3;
            }

            if (user is null)
            {
                user = new ApplicationUser
                {
                    UserName = email,
                    Email = email,
                    FirstName = firstName!,
                    LastName = lastName!,
                    EmailConfirmed = true,
                    AccountStatus = "active"
                };

                var created = await userManager.CreateAsync(user, password!);

                if (!created.Succeeded)
                {
                    Console.Error.WriteLine(
                        string.Join("; ", created.Errors.Select(e => e.Description)));

                    return 3;
                }
            }

            if (!await userManager.IsInRoleAsync(user, "Admin"))
            {
                var roleResult = await userManager.AddToRoleAsync(user, "Admin");

                if (!roleResult.Succeeded)
                {
                    Console.Error.WriteLine(
                        string.Join("; ", roleResult.Errors.Select(e => e.Description)));

                    return 4;
                }
            }

            Console.WriteLine("Admin account is ready.");
            return 0;
        }
    }

}