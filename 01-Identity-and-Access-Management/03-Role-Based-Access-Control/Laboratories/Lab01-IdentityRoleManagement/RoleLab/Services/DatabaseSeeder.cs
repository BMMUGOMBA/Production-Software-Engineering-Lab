using ClaimsLab.Models;
using Microsoft.AspNetCore.Identity;

namespace ClaimsLab.Services;

public static class DatabaseSeeder
{
    public static async Task SeedAsync(
        IServiceProvider services,
        string password)
    {
        using var scope = services.CreateScope();

        var roleManager = scope.ServiceProvider
            .GetRequiredService<RoleManager<IdentityRole>>();

        var userManager = scope.ServiceProvider
            .GetRequiredService<UserManager<ApplicationUser>>();

        string[] roles =
        [
            "Administrator",
            "Operator",
            "Viewer"
        ];

        foreach (var role in roles)
        {
            if (!await roleManager.RoleExistsAsync(role))
            {
                EnsureSuccess(
                    await roleManager.CreateAsync(
                        new IdentityRole(role)));
            }
        }

        await CreateUserAsync(
            userManager,
            "alice@example.com",
            password,
            "Administrator");

        await CreateUserAsync(
            userManager,
            "bob@example.com",
            password,
            "Operator");

        await CreateUserAsync(
            userManager,
            "carol@example.com",
            password,
            "Viewer");
    }

    private static async Task CreateUserAsync(
        UserManager<ApplicationUser> userManager,
        string email,
        string password,
        string role)
    {
        var user = await userManager.FindByEmailAsync(email);

        if (user is null)
        {
            user = new ApplicationUser
            {
                UserName = email,
                Email = email,
                EmailConfirmed = true
            };

            EnsureSuccess(
                await userManager.CreateAsync(user, password));
        }

        if (!await userManager.IsInRoleAsync(user, role))
        {
            EnsureSuccess(
                await userManager.AddToRoleAsync(user, role));
        }
    }

    private static void EnsureSuccess(IdentityResult result)
    {
        if (!result.Succeeded)
        {
            throw new InvalidOperationException(
                string.Join("; ",
                    result.Errors.Select(e => e.Description)));
        }
    }
}