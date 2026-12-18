
using AuthenticationLab.Data;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Xunit;

namespace AuthenticationLab.Tests;

public class AuthenticationTests : IDisposable
{
    private const string Email = "test@example.com";
    private const string Password = "TestLabPassword2026!";

    private readonly SqliteConnection _connection;
    private readonly AuthenticationApiFactory _factory;
    private readonly HttpClient _client;

    public AuthenticationTests()
    {
        _connection = new SqliteConnection(
            "Data Source=:memory:");

        _connection.Open();

        _factory = new AuthenticationApiFactory(_connection);

        _client = _factory.CreateClient(
            new WebApplicationFactoryClientOptions
            {
                BaseAddress = new Uri("https://localhost"),
                AllowAutoRedirect = false,
                HandleCookies = false
            });

        using var scope = _factory.Services.CreateScope();

        var db = scope.ServiceProvider
            .GetRequiredService<ApplicationDbContext>();

        db.Database.Migrate();
    }

    private Task<HttpResponseMessage> RegisterAsync(
        string email = Email,
        string password = Password)
    {
        return _client.PostAsJsonAsync(
            "/api/auth/register",
            new { email, password });
    }

    private Task<HttpResponseMessage> LoginAsync(
        string email = Email,
        string password = Password)
    {
        return _client.PostAsJsonAsync(
            "/api/auth/login?useCookies=false",
            new { email, password });
    }

    [Fact]
    public async Task Register_ValidUser_Returns200()
    {
        var response = await RegisterAsync();

        Assert.Equal(HttpStatusCode.OK,
            response.StatusCode);
    }

    [Fact]
    public async Task Register_DuplicateUser_Returns400()
    {
        var first = await RegisterAsync();

        Assert.Equal(HttpStatusCode.OK,
            first.StatusCode);

        var response = await RegisterAsync();

        Assert.Equal(HttpStatusCode.BadRequest,
            response.StatusCode);
    }

    [Fact]
    public async Task Register_WeakPassword_Returns400()
    {
        var response = await RegisterAsync(
            password: "123");

        Assert.Equal(HttpStatusCode.BadRequest,
            response.StatusCode);
    }

    [Fact]
    public async Task Login_ValidCredentials_Returns200()
    {
        var registration = await RegisterAsync();

        Assert.Equal(HttpStatusCode.OK,
            registration.StatusCode);

        var response = await LoginAsync();

        Assert.Equal(HttpStatusCode.OK,
            response.StatusCode);
    }

    [Fact]
    public async Task Login_InvalidPassword_Returns401()
    {
        var registration = await RegisterAsync();

        Assert.Equal(HttpStatusCode.OK,
            registration.StatusCode);

        var response = await LoginAsync(
            password: "IncorrectPassword123!");

        Assert.Equal(HttpStatusCode.Unauthorized,
            response.StatusCode);
    }

    [Fact]
    public async Task Login_NonexistentUser_Returns401()
    {
        var response = await LoginAsync(
            email: "nonexistent@example.com");

        Assert.Equal(HttpStatusCode.Unauthorized,
            response.StatusCode);
    }

    [Fact]
    public async Task Profile_WithoutToken_Returns401()
    {
        var response = await _client.GetAsync(
            "/api/profile");

        Assert.Equal(HttpStatusCode.Unauthorized,
            response.StatusCode);
    }

    [Fact]
    public async Task Profile_InvalidToken_Returns401()
    {
        _client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue(
                "Bearer", "invalid-test-token");

        var response = await _client.GetAsync(
            "/api/profile");

        Assert.Equal(HttpStatusCode.Unauthorized,
            response.StatusCode);
    }

    [Fact]
    public async Task Profile_ValidToken_Returns200()
    {
        var registration = await RegisterAsync();

        Assert.Equal(HttpStatusCode.OK,
            registration.StatusCode);

        var loginResponse = await LoginAsync();

        Assert.Equal(HttpStatusCode.OK,
            loginResponse.StatusCode);

        using var loginJson = JsonDocument.Parse(
            await loginResponse.Content.ReadAsStringAsync());

        var token = loginJson.RootElement
            .GetProperty("accessToken")
            .GetString();

        Assert.False(string.IsNullOrWhiteSpace(token));

        _client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", token);

        var response = await _client.GetAsync(
            "/api/profile");

        Assert.Equal(HttpStatusCode.OK,
            response.StatusCode);

        using var profileJson = JsonDocument.Parse(
            await response.Content.ReadAsStringAsync());

        Assert.Equal(Email,
            profileJson.RootElement
                .GetProperty("email")
                .GetString());
    }

    [Fact]
    public async Task Health_WithoutToken_Returns200()
    {
        var response = await _client.GetAsync(
            "/api/health");

        Assert.Equal(HttpStatusCode.OK,
            response.StatusCode);
    }

    public void Dispose()
    {
        _client.Dispose();
        _factory.Dispose();
        _connection.Dispose();
    }
}
