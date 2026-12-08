using Microsoft.AspNetCore.Identity;
using VeterinerKlinigi.Web.Constants;

namespace VeterinerKlinigi.Web.Data;

public static class DbSeeder
{
    public static async Task SeedAsync(IServiceProvider services)
    {
        var roleManager =
            services.GetRequiredService<RoleManager<IdentityRole>>();

        var userManager =
            services.GetRequiredService<UserManager<IdentityUser>>();

        var configuration =
            services.GetRequiredService<IConfiguration>();

        var environment =
            services.GetRequiredService<IWebHostEnvironment>();

        string[] roles =
        {
            RoleNames.Admin,
            RoleNames.Veteriner,
            RoleNames.Uye
        };

        foreach (var role in roles)
        {
            if (!await roleManager.RoleExistsAsync(role))
            {
                EnsureSuccess(
                    await roleManager.CreateAsync(new IdentityRole(role)));
            }
        }

        if (!environment.IsDevelopment())
            return;

        var adminPassword = configuration["SeedAdmin:Password"];

        if (string.IsNullOrWhiteSpace(adminPassword))
            return;

        const string adminEmail = "b241200038@sakarya.edu.tr";

        var admin = await userManager.FindByEmailAsync(adminEmail);

        if (admin == null)
        {
            var db = services.GetRequiredService<ApplicationDbContext>();

            await using var transaction =
                await db.Database.BeginTransactionAsync();

            admin = new IdentityUser
            {
                UserName = adminEmail,
                Email = adminEmail,
                EmailConfirmed = true
            };

            admin.PasswordHash = userManager.PasswordHasher
                .HashPassword(admin, adminPassword);

            EnsureSuccess(await userManager.CreateAsync(admin));

            EnsureSuccess(
                await userManager.AddToRoleAsync(admin, RoleNames.Admin));

            await transaction.CommitAsync();
        }
        else if (!await userManager.IsInRoleAsync(admin, RoleNames.Admin))
        {
            throw new InvalidOperationException(
                "Admin e-posta adresi başka bir kullanıcıya ait.");
        }
    }

    private static void EnsureSuccess(IdentityResult result)
    {
        if (!result.Succeeded)
        {
            throw new InvalidOperationException(
                string.Join("; ", result.Errors.Select(e => e.Description)));
        }
    }
}