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
            "Finance");
        
        await CreateUserAsync(
            userManager,
            "bob@example.com",
            password,
            "IT"
        );

    }

     private static async Task CreateUserAsync(
        UserManager<ApplicationUser> userManager,
        string email,
        string password,
        string department)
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

            var result = await userManager.CreateAsync(
                user, password);

            EnsureSuccess(result);
        }

        var claims = await userManager.GetClaimsAsync(user);

        if (!claims.Any(c =>
            c.Type == "department" &&
            c.Value == department))
        {
            var result = await userManager.AddClaimAsync(
                user,
                new Claim("department", department));

            EnsureSuccess(result);
        }
    }

    private static void EnsureSuccess(IdentityResult result)
    {
        if (result.Succeeded)
            return;

        throw new InvalidOperationException(
            string.Join("; ",
                result.Errors.Select(e => e.Description)));
    }
}