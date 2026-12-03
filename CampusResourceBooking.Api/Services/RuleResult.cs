namespace CampusResourceBooking.Api.Services
{
    // Outcome of a pure business-rule check (no database involved)
    public sealed record RuleResult(bool IsAllowed, ServiceError Error = ServiceError.None, string? Message = null)
    {
        public static RuleResult Allowed() => new(true);

        public static RuleResult Denied(ServiceError error, string message) => new(false, error, message);
    }
}
