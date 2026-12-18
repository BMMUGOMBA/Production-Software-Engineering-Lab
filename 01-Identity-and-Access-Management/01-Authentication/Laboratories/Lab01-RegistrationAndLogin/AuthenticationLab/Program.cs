using AuthenticationLab.Data;
using AuthenticationLab.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using System.Security.Claims;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<ApplicationDbContext>(
    options => options.UseSqlite(
        builder.Configuration.GetConnectionString("DefaultConnection")
    )
);

builder.Services.AddIdentityApiEndpoints<ApplicationUser>(
    options =>
    {
        options.Password.RequiredLength =16;
        options.Lockout.MaxFailedAccessAttempts = 5;
        options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
    }
)
.AddEntityFrameworkStores<ApplicationDbContext>();

builder.Services.AddAuthorization();
var app = builder.Build();
app.UseHttpsRedirection();
app.UseAuthentication();
app.UseAuthorization();

app.MapGroup("/api/auth")
    .MapIdentityApi<ApplicationUser>();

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

app.MapGet("/api/health",() =>
{
    return Results.Ok(new
    {
        Status = "Healthy",
        Service = "AuthenticationLab"
    });
})
.AllowAnonymous();

app.MapGet("/api/whoami", (ClaimsPrincipal user) =>
{
    return Results.Ok(new
    {
        UserId = user.FindFirstValue(
            ClaimTypes.NameIdentifier)
    });
})
.RequireAuthorization();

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