using System.Security.Claims;
using ClaimsLab.Authorization;
using ClaimsLab.DTOs;
using Microsoft.AspNetCore.Authorization;
using ClaimsLab.Data;
using ClaimsLab.Models;
using ClaimsLab.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authentication.BearerToken;
using Microsoft.AspNetCore.Identity;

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

    options.AddPolicy("ApprovePayments", policy =>
    {
        policy.RequireAuthenticatedUser();

        policy.RequireClaim(
            "department", "Finance");

        policy.RequireClaim(
            "permission", "payments.approve");
    });

    options.AddPolicy("ReadPayments", policy =>
    {
        policy.RequireAuthenticatedUser();

        policy.RequireClaim(
            "department", "Finance");

        policy.RequireAssertion(context =>
            context.User.HasClaim(
                "permission", "payments.read")
            ||
            context.User.HasClaim(
                "permission", "payments.approve"));
    });

    options.AddPolicy("DocumentOwner", policy =>
    {
        policy.RequireAuthenticatedUser();

        policy.AddRequirements(
            new DocumentOwnerRequirement());
    });
});

builder.Services.AddSingleton<
    IAuthorizationHandler,
    DocumentOwnerHandler>();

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

app.MapGet("/api/payments", () =>
{
    return Results.Ok(new[]
    {
        new
        {
            id = 1,
            amount = 500,
            status = "Pending"
        },
        new
        {
            id = 2,
            amount = 1200,
            status = "Pending"
        }
    });
})
.RequireAuthorization("ReadPayments");

app.MapGet("/api/payments/approval-access", () =>
{
    return Results.Ok(new
    {
        message = "Payment approval access granted"
    });
})
.RequireAuthorization("ApprovePayments");

app.MapPost("/api/documents", async (
    CreateDocumentRequest request,
    ClaimsPrincipal user,
    ApplicationDbContext db) =>
{
    var userId = user.FindFirstValue(
        ClaimTypes.NameIdentifier);

    if (string.IsNullOrEmpty(userId))
        return Results.Forbid();

    if (string.IsNullOrWhiteSpace(request.Title) ||
        request.Title.Length > 120 ||
        string.IsNullOrWhiteSpace(request.Content) ||
        request.Content.Length > 5000)
    {
        return Results.BadRequest(
            "Invalid document title or content.");
    }

    var document = new Document
    {
        Title = request.Title.Trim(),
        Content = request.Content,
        OwnerId = userId,
        CreatedAt = DateTime.UtcNow
    };

    db.Documents.Add(document);

    await db.SaveChangesAsync();

    return Results.Created(
        $"/api/documents/{document.Id}",
        new
        {
            document.Id,
            document.Title,
            document.Content,
            document.CreatedAt
        });
})
.RequireAuthorization();

app.MapGet("/api/documents", async (
    ClaimsPrincipal user,
    ApplicationDbContext db) =>
{
    var userId = user.FindFirstValue(
        ClaimTypes.NameIdentifier);

    if (string.IsNullOrEmpty(userId))
        return Results.Forbid();

    var documents = await db.Documents
        .AsNoTracking()
        .Where(d => d.OwnerId == userId)
        .Select(d => new
        {
            d.Id,
            d.Title,
            d.CreatedAt
        })
        .ToListAsync();

    return Results.Ok(documents);
})
.RequireAuthorization();

app.MapGet("/api/documents/{id:int}", async (
    int id,
    ClaimsPrincipal user,
    ApplicationDbContext db,
    IAuthorizationService authorizationService) =>
{
    var document = await db.Documents
        .AsNoTracking()
        .FirstOrDefaultAsync(d => d.Id == id);

    if (document is null)
        return Results.NotFound();

    var result = await authorizationService.AuthorizeAsync(
        user,
        document,
        "DocumentOwner");

    if (!result.Succeeded)
        return Results.NotFound();

    return Results.Ok(new
    {
        document.Id,
        document.Title,
        document.Content,
        document.CreatedAt
    });
})
.RequireAuthorization();

app.MapDelete("/api/documents/{id:int}", async (
    int id,
    ClaimsPrincipal user,
    ApplicationDbContext db,
    IAuthorizationService authorizationService) =>
{
    var document = await db.Documents.FindAsync(id);

    if (document is null)
        return Results.NotFound();

    var result = await authorizationService.AuthorizeAsync(
        user,
        document,
        "DocumentOwner");

    if (!result.Succeeded)
        return Results.NotFound();

    db.Documents.Remove(document);

    await db.SaveChangesAsync();

    return Results.NoContent();
})
.RequireAuthorization();

app.MapPost("/api/tenants/{tenantId:int}/assets", async (
    int tenantId,
    CreateAssetRequest request,
    ClaimsPrincipal user,
    ApplicationDbContext db) =>
{
    if (!await TenantAccess.IsMemberAsync(user, tenantId, db))
        return Results.NotFound();

    if (string.IsNullOrWhiteSpace(request.Name) ||
        string.IsNullOrWhiteSpace(request.Type))
    {
        return Results.BadRequest("Name and type are required.");
    }

    var asset = new TenantAsset
    {
        TenantId = tenantId,
        Name = request.Name.Trim(),
        Type = request.Type.Trim(),
        Status = "Pending"
    };

    db.TenantAssets.Add(asset);

    await db.SaveChangesAsync();

    return Results.Created(
        $"/api/tenants/{tenantId}/assets/{asset.Id}",
        asset);
})
.RequireAuthorization();
app.MapGet("/api/tenants/{tenantId:int}/assets", async (
    int tenantId,
    ClaimsPrincipal user,
    ApplicationDbContext db) =>
{
    if (!await TenantAccess.IsMemberAsync(user, tenantId, db))
        return Results.NotFound();

    var assets = await db.TenantAssets
        .AsNoTracking()
        .Where(a => a.TenantId == tenantId)
        .ToListAsync();

    return Results.Ok(assets);
})
.RequireAuthorization();

app.MapGet(
    "/api/tenants/{tenantId:int}/assets/{id:int}",
    async (
        int tenantId,
        int id,
        ClaimsPrincipal user,
        ApplicationDbContext db) =>
{
    if (!await TenantAccess.IsMemberAsync(user, tenantId, db))
        return Results.NotFound();

    var asset = await db.TenantAssets
        .AsNoTracking()
        .FirstOrDefaultAsync(a =>
            a.Id == id &&
            a.TenantId == tenantId);

    return asset is null
        ? Results.NotFound()
        : Results.Ok(asset);
})
.RequireAuthorization();

app.MapDelete(
    "/api/tenants/{tenantId:int}/assets/{id:int}",
    async (
        int tenantId,
        int id,
        ClaimsPrincipal user,
        ApplicationDbContext db) =>
{
    if (!await TenantAccess.IsMemberAsync(user, tenantId, db))
        return Results.NotFound();

    var asset = await db.TenantAssets
        .FirstOrDefaultAsync(a =>
            a.Id == id &&
            a.TenantId == tenantId);

    if (asset is null)
        return Results.NotFound();

    db.TenantAssets.Remove(asset);

    await db.SaveChangesAsync();

    return Results.NoContent();
})
.RequireAuthorization();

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

    await TenantSeeder.SeedAsync(app.Services);
}

app.Run();

public partial class Program { }