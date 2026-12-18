
using AuthenticationLab.Data;
using AuthenticationLab.Models;
using AuthenticationLab.Extensions;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

var builder = WebApplication.CreateBuilder(args);

// Database configuration
builder.Services.AddDbContext<ApplicationDbContext>(
    options => options.UseSqlite(
        builder.Configuration.GetConnectionString(
            "DefaultConnection")
    )
);

// Identity configuration
builder.Services.AddApplicationIdentity(
    builder.Configuration
);

builder.Services.AddAuthorization();

var app = builder.Build();

// Middleware pipeline
app.UseHttpsRedirection();
app.UseAuthentication();
app.UseAuthorization();

// Identity API endpoints
app.MapGroup("/api/auth")
    .MapIdentityApi<ApplicationUser>();

// Public health endpoint
app.MapGet("/api/health", () =>
{
    return Results.Ok(new
    {
        Status = "Healthy",
        Service = "AuthenticationLab"
    });
})
.AllowAnonymous();

// Authenticated profile
app.MapGet("/api/profile", (ClaimsPrincipal user) =>
{
    return Results.Ok(new
    {
        UserId = user.FindFirstValue(
            ClaimTypes.NameIdentifier),

        Email = user.FindFirstValue(
            ClaimTypes.Email)
    });
})
.RequireAuthorization();

// Authenticated user identifier
app.MapGet("/api/whoami", (ClaimsPrincipal user) =>
{
    return Results.Ok(new
    {
        UserId = user.FindFirstValue(
            ClaimTypes.NameIdentifier)
    });
})
.RequireAuthorization();

// Account security status
app.MapGet("/api/account/status", async (
    ClaimsPrincipal principal,
    UserManager<ApplicationUser> userManager) =>
{
    var user = await userManager.GetUserAsync(principal);

    if (user is null)
    {
        return Results.Unauthorized();
    }

    return Results.Ok(new
    {
        user.EmailConfirmed,
        user.TwoFactorEnabled
    });
})
.RequireAuthorization();

app.Run();


public partial class Program
{
}