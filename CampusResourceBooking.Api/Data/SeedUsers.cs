namespace CampusResourceBooking.Api.Data
{
    // Demo accounts. IdentitySeeder creates them (with these fixed ids) when a seed password
    // is configured, and DbSeeder's sample bookings reference the same ids.
    public record SeedUser(string Id, string Email, string FullName, string Role);

    public static class SeedUsers
    {
        public static readonly SeedUser Admin = new("a1000000-0000-0000-0000-000000000001", "admin@campus.test", "Campus Admin", "Admin");
        public static readonly SeedUser Alice = new("a1000000-0000-0000-0000-000000000002", "alice@campus.test", "Alice Tremblay", "Member");
        public static readonly SeedUser Bob = new("a1000000-0000-0000-0000-000000000003", "bob@campus.test", "Bob Gagnon", "Member");
        public static readonly SeedUser Chloe = new("a1000000-0000-0000-0000-000000000004", "chloe@campus.test", "Chloe Roy", "Member");

        public static readonly SeedUser[] All = { Admin, Alice, Bob, Chloe };
    }
}
