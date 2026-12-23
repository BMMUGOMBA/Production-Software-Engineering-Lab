using ClaimsLab.Data;
using ClaimsLab.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace ClaimsLab.Services;

public static class TenantSeeder
{
    public static async Task SeedAsync(
        IServiceProvider services)
    {
        using var scope = services.CreateScope();

        var db = scope.ServiceProvider
            .GetRequiredService<ApplicationDbContext>();

        var userManager = scope.ServiceProvider
            .GetRequiredService<UserManager<ApplicationUser>>();

        if (!await db.Tenants.AnyAsync(t => t.Id == 1))
        {
            db.Tenants.Add(new Tenant
            {
                Id = 1,
                Name = "Company A"
            });
        }

        if (!await db.Tenants.AnyAsync(t => t.Id == 2))
        {
            db.Tenants.Add(new Tenant
            {
                Id = 2,
                Name = "Company B"
            });
        }

        await db.SaveChangesAsync();

        await AddMembershipAsync(
            db, userManager, 1, "alice@example.com");

        await AddMembershipAsync(
            db, userManager, 1, "carol@example.com");

        await AddMembershipAsync(
            db, userManager, 2, "bob@example.com");

        await db.SaveChangesAsync();
    }

    private static async Task AddMembershipAsync(
        ApplicationDbContext db,
        UserManager<ApplicationUser> userManager,
        int tenantId,
        string email)
    {
        var user = await userManager.FindByEmailAsync(email)
            ?? throw new InvalidOperationException(
                $"User not found: {email}");

        var exists = await db.TenantMemberships.AnyAsync(m =>
            m.TenantId == tenantId &&
            m.UserId == user.Id);

        if (!exists)
        {
            db.TenantMemberships.Add(new TenantMembership
            {
                TenantId = tenantId,
                UserId = user.Id
            });
        }
    }
}