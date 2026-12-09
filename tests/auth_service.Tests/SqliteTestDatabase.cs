using Infra.Persistence;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace auth_service.Tests;

/// <summary>
/// An in-memory SQLite database that lives as long as this object. Unlike the EF InMemory
/// provider, SQLite enforces constraints such as the unique index on User.Email.
/// </summary>
public sealed class SqliteTestDatabase : IDisposable
{
    public SqliteConnection Connection { get; }

    public SqliteTestDatabase()
    {
        Connection = new SqliteConnection("DataSource=:memory:");
        Connection.Open();

        using var context = CreateContext();
        context.Database.EnsureCreated();
    }

    public AuthDbContext CreateContext(params IInterceptor[] interceptors)
    {
        var options = new DbContextOptionsBuilder<AuthDbContext>()
            .UseSqlite(Connection)
            .AddInterceptors(interceptors)
            .Options;

        return new AuthDbContext(options);
    }

    public void Dispose() => Connection.Dispose();
}
