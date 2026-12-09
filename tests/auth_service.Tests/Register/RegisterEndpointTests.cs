using System.Net;
using System.Net.Http.Json;
using auth_service.Features.Register;
using Infra.Persistence;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace auth_service.Tests.Register;

public sealed class AuthApiFactory : WebApplicationFactory<Program>
{
    private readonly SqliteTestDatabase _db = new();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        // Not "Development", so Program.cs does not run MySQL migrations.
        builder.UseEnvironment("Testing");

        builder.ConfigureServices(services =>
        {
            // Swap the MySQL registration for the shared in-memory SQLite database.
            services.RemoveAll<DbContextOptions<AuthDbContext>>();
            services.RemoveAll<IDbContextOptionsConfiguration<AuthDbContext>>();
            services.AddDbContext<AuthDbContext>(options => options.UseSqlite(_db.Connection));
        });
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing) _db.Dispose();
    }
}

public sealed class RegisterEndpointTests : IDisposable
{
    private readonly AuthApiFactory _factory = new();
    private readonly HttpClient _client;

    public RegisterEndpointTests()
    {
        _client = _factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
    }

    public void Dispose()
    {
        _client.Dispose();
        _factory.Dispose();
    }

    private Task<HttpResponseMessage> Register(object body) =>
        _client.PostAsJsonAsync("/api/auth/register", body, TestContext.Current.CancellationToken);

    [Fact]
    public async Task Valid_request_returns_201_with_location_and_body()
    {
        var response = await Register(new { fullName = "Test User", email = "Test@Example.com", password = "Password123" });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        var body = await response.Content.ReadFromJsonAsync<RegisterResponse>(TestContext.Current.CancellationToken);
        Assert.NotNull(body);
        Assert.Equal("test@example.com", body.Email);
        Assert.Equal($"/api/users/{body.UserId}", response.Headers.Location?.ToString());
    }

    [Fact]
    public async Task Duplicate_email_returns_409()
    {
        var request = new { fullName = "Test User", email = "test@example.com", password = "Password123" };
        await Register(request);

        var response = await Register(request);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<Dictionary<string, string>>(TestContext.Current.CancellationToken);
        Assert.Equal("Email is already registered.", body?["message"]);
    }

    [Fact]
    public async Task Invalid_request_returns_400_with_errors_per_field()
    {
        var response = await Register(new { fullName = "", email = "bad", password = "x" });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        var problem = await response.Content.ReadFromJsonAsync<ValidationProblemDetails>(TestContext.Current.CancellationToken);
        Assert.NotNull(problem);
        Assert.Contains("FullName", problem.Errors.Keys);
        Assert.Contains("Email", problem.Errors.Keys);
        Assert.Contains("Password", problem.Errors.Keys);
    }

    [Fact]
    public async Task Invalid_request_does_not_create_a_user()
    {
        await Register(new { fullName = "", email = "bad", password = "x" });

        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AuthDbContext>();
        Assert.Equal(0, await db.Users.CountAsync(TestContext.Current.CancellationToken));
    }
}
