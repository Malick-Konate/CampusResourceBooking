using System.Security.Claims;
using CampusResourceBooking.Web.Models;

namespace CampusResourceBooking.Web.Services;
public class AvailabilityService(IApiClient api) : IAvailabilityService
{
    // API dates are UTC days; combine the UTC days intersecting the campus-local day.
    public async Task<(List<TimeSlotDto> Free, List<TimeSlotDto> Busy)> GetAsync(int id, DateOnly date, ClaimsPrincipal user)
    {
        var start = CampusTime.Midnight(date);
        var end = CampusTime.Midnight(date.AddDays(1));
        var free = new List<TimeSlotDto>();
        var busy = new List<TimeSlotDto>();
        for (var day = DateOnly.FromDateTime(start); day <= DateOnly.FromDateTime(end.AddTicks(-1)); day = day.AddDays(1))
        {
            var data = await api.GetAsync<AvailabilityDto>($"api/resources/{id}/availability?date={day:yyyy-MM-dd}", user);
            free.AddRange(data.FreeSlots);
            busy.AddRange(data.BusySlots);
        }

        return (ClipMerge(free, start, end), ClipMerge(busy, start, end));
    }

    private static List<TimeSlotDto> ClipMerge(List<TimeSlotDto> slots, DateTime start, DateTime end)
    {
        var output = new List<TimeSlotDto>();
        foreach (var slot in slots.OrderBy(s => s.Start))
        {
            var s = CampusTime.AsUtc(slot.Start);
            var e = CampusTime.AsUtc(slot.End);
            if (s < start)
                s = start;
            if (e > end)
                e = end;
            if (s >= e)
                continue;
            if (output.Count > 0 && s <= output[^1].End)
            {
                var previous = output[^1];
                output[^1] = new(previous.Start, e > previous.End ? e : previous.End);
            }
            else
                output.Add(new(s, e));
        }

        return output;
    }
}
