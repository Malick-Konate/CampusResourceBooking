using CampusResourceBooking.Api.Data;
using CampusResourceBooking.Api.Models;

namespace CampusResourceBooking.Api.Tests
{
    public class IdentitySeederTests : IDisposable
    {
        private readonly TestDatabase _db = new();
        private IdentityTestHost? _host;

        public void Dispose()
        {
            _host?.Dispose();
            _db.Dispose();
        }

        private IdentityTestHost CreateHost(params (string Key, string Value)[] settings)
        {
            _host = new IdentityTestHost(_db, settings.ToDictionary(s => s.Key, s => (string?)s.Value));
            return _host;
        }

        [Fact]
        public async Task Seed_WithoutPasswords_CreatesTheRolesButNoAccounts()
        {
            var host = CreateHost();

            await IdentitySeeder.SeedAsync(host.Services, host.Config);

            Assert.True(await host.RoleManager.RoleExistsAsync(Roles.Member));
            Assert.True(await host.RoleManager.RoleExistsAsync(Roles.Admin));
            Assert.False(host.UserManager.Users.Any());
        }

        [Fact]
        public async Task Seed_WithAnAdminPassword_CreatesTheAdminWithBothRoles()
        {
            var host = CreateHost(("Seed:AdminPassword", IdentityTestHost.StrongPassword));

            await IdentitySeeder.SeedAsync(host.Services, host.Config);

            var admin = await host.UserManager.FindByIdAsync(SeedUsers.Admin.Id);
            Assert.NotNull(admin);
            Assert.Equal(SeedUsers.Admin.Email, admin!.Email);
            Assert.True(await host.UserManager.IsInRoleAsync(admin, Roles.Admin));
            Assert.True(await host.UserManager.IsInRoleAsync(admin, Roles.Member));

            // Only the admin was requested
            Assert.Single(host.UserManager.Users.ToList());
        }

        [Fact]
        public async Task Seed_WithAMemberPassword_CreatesAliceBobAndChloeWithTheirFixedIds()
        {
            var host = CreateHost(("Seed:DemoMemberPassword", IdentityTestHost.StrongPassword));

            await IdentitySeeder.SeedAsync(host.Services, host.Config);

            foreach (var seed in new[] { SeedUsers.Alice, SeedUsers.Bob, SeedUsers.Chloe })
            {
                var user = await host.UserManager.FindByIdAsync(seed.Id);
                Assert.NotNull(user);
                Assert.Equal(seed.Email, user!.Email);
                Assert.True(await host.UserManager.IsInRoleAsync(user, Roles.Member));
                Assert.False(await host.UserManager.IsInRoleAsync(user, Roles.Admin));
            }

            Assert.Equal(3, host.UserManager.Users.Count());
        }

        [Fact]
        public async Task Seed_CanBeRunTwiceWithoutDuplicatingAnything()
        {
            var host = CreateHost(
                ("Seed:AdminPassword", IdentityTestHost.StrongPassword),
                ("Seed:DemoMemberPassword", IdentityTestHost.StrongPassword));

            await IdentitySeeder.SeedAsync(host.Services, host.Config);
            await IdentitySeeder.SeedAsync(host.Services, host.Config);

            Assert.Equal(4, host.UserManager.Users.Count());
        }

        [Fact]
        public async Task Seed_UsesTheConfiguredAdminEmail()
        {
            var host = CreateHost(
                ("Seed:AdminPassword", IdentityTestHost.StrongPassword),
                ("Seed:AdminEmail", "real.admin@example.com"));

            await IdentitySeeder.SeedAsync(host.Services, host.Config);

            var admin = await host.UserManager.FindByEmailAsync("real.admin@example.com");
            Assert.NotNull(admin);
            Assert.True(await host.UserManager.IsInRoleAsync(admin!, Roles.Admin));
        }

        [Fact]
        public async Task Seed_DoesNotPromoteAnExistingAccountThatUsesTheSameEmail()
        {
            var host = CreateHost(("Seed:AdminPassword", IdentityTestHost.StrongPassword));
            var existing = await host.AddUserAsync(SeedUsers.Admin.Email, "An0ther!Password", Roles.Member);

            await IdentitySeeder.SeedAsync(host.Services, host.Config);

            Assert.NotEqual(SeedUsers.Admin.Id, existing.Id);
            Assert.False(await host.UserManager.IsInRoleAsync(existing, Roles.Admin));
            Assert.Single(host.UserManager.Users.ToList());
        }

        [Fact]
        public async Task Seed_WithAWeakAdminPassword_FailsWithAClearMessage()
        {
            var host = CreateHost(("Seed:AdminPassword", "weak"));

            var error = await Assert.ThrowsAsync<InvalidOperationException>(
                () => IdentitySeeder.SeedAsync(host.Services, host.Config));

            Assert.Contains("admin@campus.test", error.Message);
        }
    }
}
