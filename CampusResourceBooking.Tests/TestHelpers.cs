using CampusResourceBooking.Api.Context;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace CampusResourceBooking.Api.Tests
{
    // A clock we control, so "24 hours before" can be tested exactly
    public class TestTimeProvider : TimeProvider
    {
        private DateTimeOffset _now;

        public TestTimeProvider(DateTimeOffset now)
        {
            _now = now;
        }

        public override DateTimeOffset GetUtcNow() => _now;
    }

    // A real (in-memory) SQLite database per test class instance: same EF Core code paths as
    // SQL Server, including FK cascades and the concurrency token, without needing a server.
    public sealed class TestDatabase : IDisposable
    {
        private readonly SqliteConnection _connection;

        public DbContextOptions<ApplicationDbContext> Options { get; }

        public TestDatabase()
        {
            _connection = new SqliteConnection("DataSource=:memory:");
            _connection.Open();

            Options = new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseSqlite(_connection)
                .Options;

            using var context = new ApplicationDbContext(Options);
            context.Database.EnsureCreated();
        }

        public ApplicationDbContext CreateContext() => new ApplicationDbContext(Options);

        public void Dispose() => _connection.Dispose();
    }
}
