using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using ClaimsLab.Data;
using ClaimsLab.Services;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace TenantLab.Tests;

public sealed class TestLab : IAsyncDisposable
{
    private const string Password =
        "TestLabPassword2026!";

    private readonly SqliteConnection _connection;

    private readonly AuthorizationApiFactory _factory;

    public HttpClient Client { get; }

    public IServiceProvider Services => _factory.Services;

    private TestLab()
    {
        _connection = new SqliteConnection(
            "Data Source=:memory:");

        _connection.Open();

        _factory = new AuthorizationApiFactory(
            _connection);

        Client = _factory.CreateClient(
            new WebApplicationFactoryClientOptions
            {
                BaseAddress = new Uri("https://localhost"),
                AllowAutoRedirect = false,
                HandleCookies = false
            });
    }

    public static async Task<TestLab> CreateAsync()
    {
        var lab = new TestLab();

        try
        {
            using var scope = lab.Services.CreateScope();

            var db = scope.ServiceProvider
                .GetRequiredService<ApplicationDbContext>();

            await db.Database.MigrateAsync();

            await DatabaseSeeder.SeedAsync(
                lab.Services, Password);

            await TenantSeeder.SeedAsync(lab.Services);

            return lab;
        }
        catch
        {
            await lab.DisposeAsync();
            throw;
        }
    }

    public async Task<string> LoginAsync(string email)
    {
        using var response = await Client.PostAsJsonAsync(
            "/api/auth/login?useCookies=false",
            new
            {
                email,
                password = Password
            });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var json = await response.Content
            .ReadFromJsonAsync<JsonElement>();

        return json.GetProperty("accessToken")
            .GetString()!;
    }

    public async Task<HttpResponseMessage> SendAsync(
        HttpMethod method,
        string url,
        string? token = null,
        object? body = null)
    {
        using var request = new HttpRequestMessage(
            method, url);

        if (token is not null)
        {
            request.Headers.Authorization =
                new AuthenticationHeaderValue(
                    "Bearer", token);
        }

        if (body is not null)
        {
            request.Content = JsonContent.Create(body);
        }

        return await Client.SendAsync(request);
    }

    public async Task<int> CreateDocumentAsync(string token)
    {
        using var response = await SendAsync(
            HttpMethod.Post,
            "/api/documents",
            token,
            new
            {
                title = "Test Document",
                content = "Confidential test information."
            });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        var json = await response.Content
            .ReadFromJsonAsync<JsonElement>();

        return json.GetProperty("id").GetInt32();
    }

    public async Task<int> CreateAssetAsync(
        string token,
        int tenantId)
    {
        using var response = await SendAsync(
            HttpMethod.Post,
            $"/api/tenants/{tenantId}/assets",
            token,
            new
            {
                name = "Test Asset",
                type = "Server"
            });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        var json = await response.Content
            .ReadFromJsonAsync<JsonElement>();

        return json.GetProperty("id").GetInt32();
    }

    public async ValueTask DisposeAsync()
    {
        Client.Dispose();

        await _factory.DisposeAsync();

        await _connection.DisposeAsync();
    }
}