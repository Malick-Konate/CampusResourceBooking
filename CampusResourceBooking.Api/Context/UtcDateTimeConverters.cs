using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace CampusResourceBooking.Api.Context
{
    // SQL Server returns DateTime with Kind = Unspecified. These converters mark every
    // date read from the database as UTC so JSON output always ends with "Z".
    public class UtcDateTimeConverter : ValueConverter<DateTime, DateTime>
    {
        public UtcDateTimeConverter()
            : base(v => v, v => DateTime.SpecifyKind(v, DateTimeKind.Utc)) { }
    }

    public class NullableUtcDateTimeConverter : ValueConverter<DateTime?, DateTime?>
    {
        public NullableUtcDateTimeConverter()
            : base(
                v => v,
                v => v.HasValue ? DateTime.SpecifyKind(v.Value, DateTimeKind.Utc) : v) { }
    }
}
