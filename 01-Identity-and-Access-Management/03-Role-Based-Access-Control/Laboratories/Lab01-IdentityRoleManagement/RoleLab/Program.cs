using System.Security.Claims;
using ClaimsLab.Data;
using ClaimsLab.Models;
using ClaimsLab.Services;
using Microsoft.AspNetCore.Authentication.BearerToken;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlite(
        builder.Configuration.GetConnectionString(
            "DefaultConnection")));

builder.Services.AddIdentityApiEndpoints<ApplicationUser>(options =>
{
    options.Password.RequiredLength = 16;
    options.User.RequireUniqueEmail = true;
})
.AddRoles<IdentityRole>()
.AddEntityFrameworkStores<ApplicationDbContext>();

// Development token lifetime
if (builder.Environment.IsDevelopment())
{
    builder.Services.Configure<BearerTokenOptions>(
        IdentityConstants.BearerScheme,
        options =>
        {
            options.BearerTokenExpiration =
                TimeSpan.FromHours(1);
        });
}

// RBAC policies
builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("AdminOnly", policy =>
    {
        policy.RequireAuthenticatedUser();
        policy.RequireRole("Administrator");
    });

    options.AddPolicy("OperatorAccess", policy =>
    {
        policy.RequireAuthenticatedUser();

        policy.RequireRole(
            "Administrator",
            "Operator");
    });

    options.AddPolicy("AssetReadAccess", policy =>
    {
        policy.RequireAuthenticatedUser();

        policy.RequireRole(
            "Administrator",
            "Operator",
            "Viewer");
    });
});

var app = builder.Build();

app.UseHttpsRedirection();

app.UseAuthentication();
app.UseAuthorization();

app.MapGroup("/api/auth")
    .MapIdentityApi<ApplicationUser>();

// Public endpoint
app.MapGet("/api/health", () =>
    Results.Ok(new
    {
        status = "Healthy"
    }));

// Authenticated user profile
app.MapGet("/api/profile", (ClaimsPrincipal user) =>
{
    return Results.Ok(new
    {
        userId = user.FindFirstValue(
            ClaimTypes.NameIdentifier),

        email = user.FindFirstValue(
            ClaimTypes.Email),

        roles = user.FindAll(ClaimTypes.Role)
            .Select(c => c.Value)
            .ToArray()
    });
})
.RequireAuthorization();

// Administrator endpoint
app.MapGet("/api/admin/dashboard", () =>
{
    return Results.Ok(new
    {
        message = "Administrator dashboard"
    });
})
.RequireAuthorization("AdminOnly");

// Asset operations endpoint
app.MapGet("/api/assets/operations", () =>
{
    return Results.Ok(new
    {
        message = "Asset operations access granted"
    });
})
.RequireAuthorization("OperatorAccess");

// Asset viewing endpoint
app.MapGet("/api/assets", () =>
{
    return Results.Ok(new[]
    {
        new
        {
            id = 1,
            name = "Base Station A",
            status = "Online"
        },
        new
        {
            id = 2,
            name = "Solar Installation B",
            status = "Offline"
        }
    });
})
.RequireAuthorization("AssetReadAccess");

// Development-only seeding
if (app.Environment.IsDevelopment() &&
    args.Contains("--seed-lab"))
{
    var password = Environment.GetEnvironmentVariable(
        "RBAC_LAB_PASSWORD");

    if (string.IsNullOrWhiteSpace(password))
    {
        throw new InvalidOperationException(
            "RBAC_LAB_PASSWORD must be configured.");
    }

    await DatabaseSeeder.SeedAsync(
        app.Services, password);
}

app.Run();

public partial class Program { }