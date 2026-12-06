using CampusResourceBooking.Api.Context;
using CampusResourceBooking.Api.Models;
using CampusResourceBooking.Api.Services;
using Microsoft.Data.Sqlite;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;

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

        public SqliteConnection Connection => _connection;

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

    // The real Identity configuration (AddCampusIdentity) running on the same in-memory SQLite database
    public sealed class IdentityTestHost : IDisposable
    {
        public const string StrongPassword = "Str0ng!Passw0rd";

        private readonly ServiceProvider _provider;
        private readonly IServiceScope _scope;

        public IConfiguration Config { get; }

        public IServiceProvider Services => _scope.ServiceProvider;

        public UserManager<ApplicationUser> UserManager => Services.GetRequiredService<UserManager<ApplicationUser>>();

        public RoleManager<IdentityRole> RoleManager => Services.GetRequiredService<RoleManager<IdentityRole>>();

        public IdentityTestHost(TestDatabase database, Dictionary<string, string?>? extraSettings = null)
        {
            var settings = new Dictionary<string, string?>
            {
                ["Jwt:Key"] = "unit-test-signing-key-that-is-at-least-32-bytes-long",
                ["Jwt:Issuer"] = "test-issuer",
                ["Jwt:Audience"] = "test-audience",
                ["Jwt:ExpiryMinutes"] = "30"
            };
            if (extraSettings != null)
            {
                foreach (var pair in extraSettings) settings[pair.Key] = pair.Value;
            }

            Config = new ConfigurationBuilder().AddInMemoryCollection(settings).Build();

            var services = new ServiceCollection();
            services.AddLogging();
            services.AddSingleton<TimeProvider>(TimeProvider.System);
            services.AddDbContext<ApplicationDbContext>(options => options.UseSqlite(database.Connection));
            services.AddCampusIdentity();

            _provider = services.BuildServiceProvider();
            _scope = _provider.CreateScope();
        }

        public AccountService CreateAccountService()
            => new(UserManager, new JwtTokenGenerator(Config), NullLogger<AccountService>.Instance);

        public async Task EnsureRolesAsync()
        {
            foreach (var role in Roles.All)
            {
                if (!await RoleManager.RoleExistsAsync(role))
                    await RoleManager.CreateAsync(new IdentityRole(role));
            }
        }

        public async Task<ApplicationUser> AddUserAsync(string email, string password, params string[] roles)
        {
            await EnsureRolesAsync();

            var user = new ApplicationUser { UserName = email, Email = email, FullName = "Test " + email };
            var created = await UserManager.CreateAsync(user, password);
            Assert.True(created.Succeeded, string.Join("; ", created.Errors.Select(e => e.Description)));

            foreach (var role in roles)
            {
                var added = await UserManager.AddToRoleAsync(user, role);
                Assert.True(added.Succeeded);
            }

            return user;
        }

        public void Dispose()
        {
            _scope.Dispose();
            _provider.Dispose();
        }
    }
}
