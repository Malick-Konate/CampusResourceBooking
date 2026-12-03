namespace CampusResourceBooking.Api.Models
{
    public static class Roles
    {
        public const string Member = "Member";
        public const string Admin = "Admin";

        // Used in [Authorize(Roles = ...)] - an Admin can do everything a Member can
        public const string MemberOrAdmin = Member + "," + Admin;

        public static readonly string[] All = { Member, Admin };
    }
}
