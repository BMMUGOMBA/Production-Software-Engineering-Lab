using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using ClaimsLab.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace TenantLab.Tests;

public class AuthorizationTests
{
    [Theory]
    [InlineData("alice@example.com", "/api/finance/reports", 200)]
    [InlineData("alice@example.com", "/api/it/reports", 403)]
    [InlineData("bob@example.com", "/api/finance/reports", 403)]
    [InlineData("bob@example.com", "/api/it/reports", 200)]
    public async Task ClaimsBasedAuthorization(
        string email,
        string endpoint,
        int expectedStatus)
    {
        await using var lab = await TestLab.CreateAsync();

        var token = await lab.LoginAsync(email);

        using var response = await lab.SendAsync(
            HttpMethod.Get, endpoint, token);

        Assert.Equal(
            expectedStatus,
            (int)response.StatusCode);
    }

    [Theory]
    [InlineData("alice@example.com", "/api/payments", 200)]
    [InlineData("alice@example.com", "/api/payments/approval-access", 200)]
    [InlineData("bob@example.com", "/api/payments", 403)]
    [InlineData("bob@example.com", "/api/payments/approval-access", 403)]
    [InlineData("carol@example.com", "/api/payments", 200)]
    [InlineData("carol@example.com", "/api/payments/approval-access", 403)]
    public async Task PolicyBasedAuthorization(
        string email,
        string endpoint,
        int expectedStatus)
    {
        await using var lab = await TestLab.CreateAsync();

        var token = await lab.LoginAsync(email);

        using var response = await lab.SendAsync(
            HttpMethod.Get, endpoint, token);

        Assert.Equal(
            expectedStatus,
            (int)response.StatusCode);
    }

    [Theory]
    [InlineData("/api/finance/reports")]
    [InlineData("/api/payments")]
    [InlineData("/api/documents")]
    [InlineData("/api/tenants/1/assets")]
    public async Task AnonymousAccess_IsRejected(
        string endpoint)
    {
        await using var lab = await TestLab.CreateAsync();

        using var response = await lab.SendAsync(
            HttpMethod.Get, endpoint);

        Assert.Equal(
            HttpStatusCode.Unauthorized,
            response.StatusCode);
    }

    [Fact]
    public async Task InvalidToken_IsRejected()
    {
        await using var lab = await TestLab.CreateAsync();

        using var response = await lab.SendAsync(
            HttpMethod.Get,
            "/api/documents",
            "invalid-test-token");

        Assert.Equal(
            HttpStatusCode.Unauthorized,
            response.StatusCode);
    }

    [Fact]
    public async Task DocumentOwner_CanReadAndDelete()
    {
        await using var lab = await TestLab.CreateAsync();

        var alice = await lab.LoginAsync(
            "alice@example.com");

        var id = await lab.CreateDocumentAsync(alice);

        using var read = await lab.SendAsync(
            HttpMethod.Get,
            $"/api/documents/{id}",
            alice);

        Assert.Equal(HttpStatusCode.OK, read.StatusCode);

        using var delete = await lab.SendAsync(
            HttpMethod.Delete,
            $"/api/documents/{id}",
            alice);

        Assert.Equal(
            HttpStatusCode.NoContent,
            delete.StatusCode);

        using var afterDelete = await lab.SendAsync(
            HttpMethod.Get,
            $"/api/documents/{id}",
            alice);

        Assert.Equal(
            HttpStatusCode.NotFound,
            afterDelete.StatusCode);
    }

    [Fact]
    public async Task NonOwner_CannotReadListOrDeleteDocument()
    {
        await using var lab = await TestLab.CreateAsync();

        var alice = await lab.LoginAsync(
            "alice@example.com");

        var bob = await lab.LoginAsync(
            "bob@example.com");

        var id = await lab.CreateDocumentAsync(alice);

        using var read = await lab.SendAsync(
            HttpMethod.Get,
            $"/api/documents/{id}",
            bob);

        Assert.Equal(
            HttpStatusCode.NotFound,
            read.StatusCode);

        using var delete = await lab.SendAsync(
            HttpMethod.Delete,
            $"/api/documents/{id}",
            bob);

        Assert.Equal(
            HttpStatusCode.NotFound,
            delete.StatusCode);

        using var list = await lab.SendAsync(
            HttpMethod.Get,
            "/api/documents",
            bob);

        Assert.Equal(HttpStatusCode.OK, list.StatusCode);

        var documents = await list.Content
            .ReadFromJsonAsync<JsonElement>();

        Assert.Equal(0, documents.GetArrayLength());

        using var verification = await lab.SendAsync(
            HttpMethod.Get,
            $"/api/documents/{id}",
            alice);

        Assert.Equal(
            HttpStatusCode.OK,
            verification.StatusCode);
    }

    [Fact]
    public async Task SameTenantMembers_CanShareAssets()
    {
        await using var lab = await TestLab.CreateAsync();

        var alice = await lab.LoginAsync(
            "alice@example.com");

        var carol = await lab.LoginAsync(
            "carol@example.com");

        var id = await lab.CreateAssetAsync(alice, 1);

        using var response = await lab.SendAsync(
            HttpMethod.Get,
            $"/api/tenants/1/assets/{id}",
            carol);

        Assert.Equal(
            HttpStatusCode.OK,
            response.StatusCode);
    }

    [Fact]
    public async Task CrossTenantAccess_IsRejected()
    {
        await using var lab = await TestLab.CreateAsync();

        var alice = await lab.LoginAsync(
            "alice@example.com");

        var bob = await lab.LoginAsync(
            "bob@example.com");

        var bobAsset = await lab.CreateAssetAsync(bob, 2);

        using var list = await lab.SendAsync(
            HttpMethod.Get,
            "/api/tenants/2/assets",
            alice);

        Assert.Equal(
            HttpStatusCode.NotFound,
            list.StatusCode);

        using var read = await lab.SendAsync(
            HttpMethod.Get,
            $"/api/tenants/2/assets/{bobAsset}",
            alice);

        Assert.Equal(
            HttpStatusCode.NotFound,
            read.StatusCode);

        using var forgedTenant = await lab.SendAsync(
            HttpMethod.Get,
            $"/api/tenants/1/assets/{bobAsset}",
            alice);

        Assert.Equal(
            HttpStatusCode.NotFound,
            forgedTenant.StatusCode);

        using var create = await lab.SendAsync(
            HttpMethod.Post,
            "/api/tenants/2/assets",
            alice,
            new
            {
                name = "Unauthorized Asset",
                type = "Server"
            });

        Assert.Equal(
            HttpStatusCode.NotFound,
            create.StatusCode);

        using var delete = await lab.SendAsync(
            HttpMethod.Delete,
            $"/api/tenants/2/assets/{bobAsset}",
            alice);

        Assert.Equal(
            HttpStatusCode.NotFound,
            delete.StatusCode);

        using var verification = await lab.SendAsync(
            HttpMethod.Get,
            $"/api/tenants/2/assets/{bobAsset}",
            bob);

        Assert.Equal(
            HttpStatusCode.OK,
            verification.StatusCode);
    }

    [Fact]
    public async Task RevokedMembership_RejectsExistingToken()
    {
        await using var lab = await TestLab.CreateAsync();

        var alice = await lab.LoginAsync(
            "alice@example.com");

        using var before = await lab.SendAsync(
            HttpMethod.Get,
            "/api/tenants/1/assets",
            alice);

        Assert.Equal(
            HttpStatusCode.OK,
            before.StatusCode);

        using (var scope = lab.Services.CreateScope())
        {
            var db = scope.ServiceProvider
                .GetRequiredService<ApplicationDbContext>();

            var user = await db.Users.SingleAsync(u =>
                u.Email == "alice@example.com");

            var membership = await db.TenantMemberships
                .SingleAsync(m =>
                    m.TenantId == 1 &&
                    m.UserId == user.Id);

            db.TenantMemberships.Remove(membership);

            await db.SaveChangesAsync();
        }

        using var after = await lab.SendAsync(
            HttpMethod.Get,
            "/api/tenants/1/assets",
            alice);

        Assert.Equal(
            HttpStatusCode.NotFound,
            after.StatusCode);
    }
}