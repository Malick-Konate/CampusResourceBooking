using System.ComponentModel.DataAnnotations;

namespace CampusResourceBooking.Web.Models;
public class BookingDto
{
    public int Id { get; set; }
    public int ResourceId { get; set; }
    public string ResourceName { get; set; } = "";
    public string UserId { get; set; } = "";
    public string UserEmail { get; set; } = "";
    public string UserFullName { get; set; } = "";
    public DateTime StartTime { get; set; }
    public DateTime EndTime { get; set; }
    public string Status { get; set; } = "";
    public string? Notes { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? ReviewedAt { get; set; }
    public string? ReviewedBy { get; set; }
    public string? RejectionReason { get; set; }
    public DateTime? CancelledAt { get; set; }
    public bool CanCancel => Status == "Pending" || (Status == "Approved" && CampusTime.AsUtc(StartTime) - DateTime.UtcNow >= TimeSpan.FromHours(24));
}

public class BookingForm
{
    [Range(1, int.MaxValue)]
    public int ResourceId { get; set; }

    [Required, DataType(DataType.DateTime), Display(Name = "Start (campus time)")]
    public DateTime? Start { get; set; }

    [Required, DataType(DataType.DateTime), Display(Name = "End (campus time)")]
    public DateTime? End { get; set; }

    [StringLength(500)]
    public string? Notes { get; set; }
}

public class BookingListVm
{
    public string? Status { get; set; }
    public int? ResourceId { get; set; }
    public List<BookingDto> Bookings { get; set; } = new();
    public List<ResourceDto> Resources { get; set; } = new();

    public static readonly string[] Statuses =
    {
        "Pending",
        "Approved",
        "Rejected",
        "Cancelled"
    };
}

public class CalendarEventDto
{
    public int BookingId { get; set; }
    public int ResourceId { get; set; }
    public string ResourceName { get; set; } = "";
    public string Title { get; set; } = "";
    public DateTime Start { get; set; }
    public DateTime End { get; set; }
    public string Status { get; set; } = "";
}

public record CalendarVm(DateOnly Month, List<CalendarEventDto> Events);
public record AdminDashboardVm(int Resources, int Pending, int Approved, int Rejected, int Cancelled);
public static class CampusTime
{
    private static readonly TimeZoneInfo Zone = FindZone();
    private static TimeZoneInfo FindZone()
    {
        try
        {
            return TimeZoneInfo.FindSystemTimeZoneById("America/Toronto");
        }
        catch (TimeZoneNotFoundException)
        {
            return TimeZoneInfo.FindSystemTimeZoneById("Eastern Standard Time");
        }
    }

    public static DateTime AsUtc(DateTime value) => value.Kind == DateTimeKind.Local ? value.ToUniversalTime() : DateTime.SpecifyKind(value, DateTimeKind.Utc);
    public static DateTime Local(DateTime value) => TimeZoneInfo.ConvertTimeFromUtc(AsUtc(value), Zone);
    public static DateOnly Today => DateOnly.FromDateTime(Local(DateTime.UtcNow));

    public static DateTime ToUtc(DateTime local)
    {
        local = DateTime.SpecifyKind(local, DateTimeKind.Unspecified);
        if (Zone.IsInvalidTime(local) || Zone.IsAmbiguousTime(local))
            throw new ArgumentException("This time is ambiguous or does not exist because of a daylight-saving change. Choose another time.");
        return TimeZoneInfo.ConvertTimeToUtc(local, Zone);
    }

    public static DateTime Midnight(DateOnly day) => ToUtc(day.ToDateTime(TimeOnly.MinValue));
    public static string Display(DateTime value) => Local(value).ToString("MMM d, yyyy h:mm tt");
    public static string StatusClass(string status) => status.ToLowerInvariant() switch
    {
        "approved" => "approved",
        "pending" => "pending",
        "rejected" => "rejected",
        "cancelled" => "cancelled",
        _ => "cancelled"
    };
}
