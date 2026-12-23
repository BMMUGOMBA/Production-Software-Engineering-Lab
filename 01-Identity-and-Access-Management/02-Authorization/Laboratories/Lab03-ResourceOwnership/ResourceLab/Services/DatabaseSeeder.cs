using System.Security.Claims;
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

        var userManager = scope.ServiceProvider
            .GetRequiredService<UserManager<ApplicationUser>>();

        await CreateUserAsync(
            userManager,
            "alice@example.com",
            password,
            "Finance",
            "payments.approve");

        await CreateUserAsync(
            userManager,
            "bob@example.com",
            password,
            "IT",
            "payments.approve");

        await CreateUserAsync(
            userManager,
            "carol@example.com",
            password,
            "Finance",
            "payments.read");
    }

    private static async Task CreateUserAsync(
        UserManager<ApplicationUser> userManager,
        string email,
        string password,
        string department,
        string permission)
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

        await AddClaimAsync(
            userManager, user, "department", department);

        await AddClaimAsync(
            userManager, user, "permission", permission);
    }

    private static async Task AddClaimAsync(
        UserManager<ApplicationUser> userManager,
        ApplicationUser user,
        string type,
        string value)
    {
        var claims = await userManager.GetClaimsAsync(user);

        if (!claims.Any(c =>
            c.Type == type && c.Value == value))
        {
            EnsureSuccess(
                await userManager.AddClaimAsync(
                    user,
                    new Claim(type, value)));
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