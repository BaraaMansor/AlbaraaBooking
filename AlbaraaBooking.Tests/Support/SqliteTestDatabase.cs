using AlbaraaBooking.Infrastructure.Persistence;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace AlbaraaBooking.Tests.Support;

/// <summary>
/// A throwaway SQLite database that lives only in memory for the duration of a test.
/// The connection is kept open because an in-memory SQLite db is dropped once its
/// last connection closes.
/// </summary>
public sealed class SqliteTestDatabase : IDisposable
{
    private readonly SqliteConnection _connection;
    private readonly DbContextOptions<BookingDbContext> _options;

    public SqliteTestDatabase()
    {
        _connection = new SqliteConnection("DataSource=:memory:");
        _connection.Open();

        _options = new DbContextOptionsBuilder<BookingDbContext>()
            .UseSqlite(_connection)
            .Options;

        using var context = CreateContext();
        context.Database.EnsureCreated();
    }

    public BookingDbContext CreateContext() => new(_options);

    public void Dispose() => _connection.Dispose();
}
