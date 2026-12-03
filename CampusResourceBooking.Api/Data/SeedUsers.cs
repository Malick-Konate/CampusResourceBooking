namespace CampusResourceBooking.Api.Data
{
    // The users live in the MVC app's Identity store. The seeded bookings below reference
    // these fixed ids, so the MVC seeder must create its users with the SAME ids
    // (IdentityUser.Id is a plain string, so it can be set manually).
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
