using System.Security.Claims;
using ClaimsLab.Data;
using ClaimsLab.Models;
using ClaimsLab.Services;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

//Database configuration
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlite(
        builder.Configuration.GetConnectionString("DefaultConnection")
    )
);

///Identity Configuration
builder.Services.AddIdentityApiEndpoints<ApplicationUser>(options =>
{
    options.Password.RequiredLength = 16;
    options.User.RequireUniqueEmail = true;
})
.AddEntityFrameworkStores<ApplicationDbContext>();

// Authorization policies
builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("FinanceOnly", policy =>
    {
        policy.RequireAuthenticatedUser();
        policy.RequireClaim("department", "Finance");
    });

    options.AddPolicy("ITOnly", policy =>
    {
        policy.RequireAuthenticatedUser();
        policy.RequireClaim("department", "IT");
    });
});

var app = builder.Build();

app.UseHttpsRedirection();

app.UseAuthentication();
app.UseAuthorization();

// Identity endpoints
app.MapGroup("/api/auth")
   .MapIdentityApi<ApplicationUser>();

// Public endpoint
app.MapGet("/api/health", () =>
{
    return Results.Ok(new
    {
        status = "Healthy"
    });
});

// Authenticated endpoint
app.MapGet("/api/profile", (ClaimsPrincipal user) =>
{
    return Results.Ok(new
    {
        userId = user.FindFirstValue(
            ClaimTypes.NameIdentifier),

        email = user.FindFirstValue(
            ClaimTypes.Email),

        department = user.FindFirstValue(
            "department")
    });
})
.RequireAuthorization();

// Finance endpoint
app.MapGet("/api/finance/reports", () =>
{
    return Results.Ok(new
    {
        message = "Access granted to Finance reports",
        department = "Finance"
    });
})
.RequireAuthorization("FinanceOnly");

// IT endpoint
app.MapGet("/api/it/reports", () =>
{
    return Results.Ok(new
    {
        message = "Access granted to IT reports",
        department = "IT"
    });
})
.RequireAuthorization("ITOnly");

// Explicit development-only test data seeding
if (app.Environment.IsDevelopment() &&
    args.Contains("--seed-lab"))
{
    var password = Environment.GetEnvironmentVariable(
        "AUTHZ_LAB_PASSWORD");

    if (string.IsNullOrWhiteSpace(password))
    {
        throw new InvalidOperationException(
            "AUTHZ_LAB_PASSWORD must be configured.");
    }

    await DatabaseSeeder.SeedAsync(
        app.Services, password);
}

app.Run();

public partial class Program { }