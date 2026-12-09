using auth_service.Features.Register;
using Infra.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace auth_service.Tests.Register;

public sealed class RegisterCommandHandlerTests : IDisposable
{
    private readonly SqliteTestDatabase _db = new();
    private readonly PasswordHasher<User> _hasher = new();

    public void Dispose() => _db.Dispose();

    private RegisterCommandHandler CreateHandler(params IInterceptor[] interceptors) =>
        new(_db.CreateContext(interceptors), _hasher);

    [Fact]
    public async Task Creates_user_and_returns_its_details()
    {
        var response = await CreateHandler().Handle(
            new RegisterCommand("Test User", "test@example.com", "Password123"),
            TestContext.Current.CancellationToken);

        Assert.NotEqual(Guid.Empty, response.UserId);
        Assert.Equal("Test User", response.FullName);
        Assert.Equal("test@example.com", response.Email);

        await using var context = _db.CreateContext();
        var saved = await context.Users.SingleAsync(TestContext.Current.CancellationToken);
        Assert.Equal(response.UserId, saved.Id);
    }

    [Fact]
    public async Task Trims_name_and_normalizes_email()
    {
        var response = await CreateHandler().Handle(
            new RegisterCommand("  Test User  ", "  Test@Example.COM ", "Password123"),
            TestContext.Current.CancellationToken);

        Assert.Equal("Test User", response.FullName);
        Assert.Equal("test@example.com", response.Email);
    }

    [Fact]
    public async Task Stores_a_hash_not_the_plain_password()
    {
        await CreateHandler().Handle(
            new RegisterCommand("Test User", "test@example.com", "Password123"),
            TestContext.Current.CancellationToken);

        await using var context = _db.CreateContext();
        var saved = await context.Users.SingleAsync(TestContext.Current.CancellationToken);

        Assert.NotEqual("Password123", saved.PasswordHash);
        Assert.Equal(
            PasswordVerificationResult.Success,
            _hasher.VerifyHashedPassword(saved, saved.PasswordHash, "Password123"));
    }

    [Fact]
    public async Task Rejects_an_email_that_is_already_registered_case_insensitively()
    {
        await CreateHandler().Handle(
            new RegisterCommand("First", "test@example.com", "Password123"),
            TestContext.Current.CancellationToken);

        await Assert.ThrowsAsync<EmailAlreadyRegisteredException>(() => CreateHandler().Handle(
            new RegisterCommand("Second", "TEST@example.com", "Password123"),
            TestContext.Current.CancellationToken));

        await using var context = _db.CreateContext();
        Assert.Equal(1, await context.Users.CountAsync(TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task Rejects_a_duplicate_inserted_after_the_existence_check()
    {
        // Simulates a concurrent request: the same email is inserted just before our save,
        // after the handler has already checked that it was free. The unique index rejects it.
        var raceInterceptor = new InsertDuplicateBeforeSaveInterceptor("test@example.com");

        await Assert.ThrowsAsync<EmailAlreadyRegisteredException>(() => CreateHandler(raceInterceptor).Handle(
            new RegisterCommand("Test User", "test@example.com", "Password123"),
            TestContext.Current.CancellationToken));

        await using var context = _db.CreateContext();
        Assert.Equal(1, await context.Users.CountAsync(TestContext.Current.CancellationToken));
    }

    private sealed class InsertDuplicateBeforeSaveInterceptor(string email) : SaveChangesInterceptor
    {
        public override async ValueTask<InterceptionResult<int>> SavingChangesAsync(
            DbContextEventData eventData,
            InterceptionResult<int> result,
            CancellationToken cancellationToken = default)
        {
            await eventData.Context!.Database.ExecuteSqlAsync(
                $"INSERT INTO Users (Id, FullName, Email, PasswordHash) VALUES ({Guid.NewGuid()}, 'Other', {email}, 'x')",
                cancellationToken);

            return result;
        }
    }
}
