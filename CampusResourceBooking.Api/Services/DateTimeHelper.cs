namespace CampusResourceBooking.Api.Services
{
    public static class DateTimeHelper
    {
        // The API works in UTC only. Values without an offset are treated as UTC.
        public static DateTime ToUtc(DateTime value)
        {
            return value.Kind switch
            {
                DateTimeKind.Utc => value,
                DateTimeKind.Local => value.ToUniversalTime(),
                _ => DateTime.SpecifyKind(value, DateTimeKind.Utc)
            };
        }
    }
}
