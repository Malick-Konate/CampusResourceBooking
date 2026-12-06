using CampusResourceBooking.Web.Models;
using CampusResourceBooking.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CampusResourceBooking.Web.Controllers;
[Authorize(Roles = "Admin")]
[AutoValidateAntiforgeryToken]
public class AdminController(IApiClient api) : Controller
{
    public async Task<IActionResult> Index()
    {
        try
        {
            var resources = await api.GetAsync<List<ResourceDto>>("api/resources", User);
            var bookings = await api.GetAsync<List<BookingDto>>("api/admin/bookings", User);
            return View(new AdminDashboardVm(resources.Count, bookings.Count(b => b.Status == "Pending"), bookings.Count(b => b.Status == "Approved"), bookings.Count(b => b.Status == "Rejected"), bookings.Count(b => b.Status == "Cancelled")));
        }
        catch (ApiFailure ex)
        {
            ViewBag.Error = ex.Message;
            return View(new AdminDashboardVm(0, 0, 0, 0, 0));
        }
    }

    public async Task<IActionResult> Resources()
    {
        try
        {
            return View(await api.GetAsync<List<ResourceDto>>("api/resources", User));
        }
        catch (ApiFailure ex)
        {
            ViewBag.Error = ex.Message;
            return View(new List<ResourceDto>());
        }
    }

    [HttpGet]
    public IActionResult CreateResource() => View("ResourceForm", new ResourceForm());
    [HttpPost]
    public async Task<IActionResult> CreateResource(ResourceForm form)
    {
        if (!ModelState.IsValid)
            return View("ResourceForm", form);
        try
        {
            await api.SendAsync(HttpMethod.Post, "api/admin/resources", User, form);
            TempData["Success"] = "Resource created.";
            return RedirectToAction(nameof(Resources));
        }
        catch (ApiFailure ex)
        {
            ModelState.AddModelError("", ex.Message);
            return View("ResourceForm", form);
        }
    }

    [HttpGet]
    public async Task<IActionResult> EditResource(int id)
    {
        if (id <= 0 || ModelState["id"]?.Errors.Count > 0)
            return BadRequest();
        try
        {
            var r = await api.GetAsync<ResourceDto>($"api/resources/{id}", User);
            ViewBag.ResourceId = id;
            return View("ResourceForm", new ResourceForm { Name = r.Name, Description = r.Description, Category = r.Category, Location = r.Location, Capacity = r.Capacity, ImageUrl = r.ImageUrl });
        }
        catch (ApiFailure ex)
        {
            TempData["Error"] = ex.Message;
            return RedirectToAction(nameof(Resources));
        }
    }

    [HttpPost]
    public async Task<IActionResult> EditResource(int id, ResourceForm form)
    {
        if (id <= 0 || ModelState["id"]?.Errors.Count > 0)
            return BadRequest();
        ViewBag.ResourceId = id;
        if (!ModelState.IsValid)
            return View("ResourceForm", form);
        try
        {
            await api.SendAsync(HttpMethod.Put, $"api/admin/resources/{id}", User, form);
            TempData["Success"] = "Resource updated.";
            return RedirectToAction(nameof(Resources));
        }
        catch (ApiFailure ex)
        {
            ModelState.AddModelError("", ex.Message);
            return View("ResourceForm", form);
        }
    }

    [HttpGet]
    public async Task<IActionResult> DeleteResource(int id)
    {
        if (id <= 0 || ModelState["id"]?.Errors.Count > 0)
            return BadRequest();
        try
        {
            return View(await api.GetAsync<ResourceDto>($"api/resources/{id}", User));
        }
        catch (ApiFailure ex)
        {
            TempData["Error"] = ex.Message;
            return RedirectToAction(nameof(Resources));
        }
    }

    [HttpPost, ActionName("DeleteResource")]
    public async Task<IActionResult> ConfirmDeleteResource(int id)
    {
        if (id <= 0 || ModelState["id"]?.Errors.Count > 0)
            return BadRequest();
        try
        {
            await api.SendAsync(HttpMethod.Delete, $"api/admin/resources/{id}", User);
            TempData["Success"] = "Resource deleted.";
        }
        catch (ApiFailure ex)
        {
            TempData["Error"] = ex.Message;
        }

        return RedirectToAction(nameof(Resources));
    }

    public async Task<IActionResult> Bookings(string? status, int? resourceId)
    {
        var vm = new BookingListVm
        {
            Status = status,
            ResourceId = resourceId
        };
        if (!ModelState.IsValid || (!string.IsNullOrEmpty(status) && !BookingListVm.Statuses.Contains(status)))
        {
            ViewBag.Error = "Invalid filter.";
            return View(vm);
        }

        try
        {
            vm.Resources = await api.GetAsync<List<ResourceDto>>("api/resources", User);
            vm.Bookings = await api.GetAsync<List<BookingDto>>(ApiClient.Query("api/admin/bookings", ("status", status), ("resourceId", resourceId?.ToString())), User);
        }
        catch (ApiFailure ex)
        {
            ViewBag.Error = ex.Message;
        }

        return View(vm);
    }

    [HttpPost]
    public async Task<IActionResult> Approve(int id)
    {
        if (id <= 0 || ModelState["id"]?.Errors.Count > 0)
            return BadRequest();
        try
        {
            await api.SendAsync(HttpMethod.Post, $"api/admin/bookings/{id}/approve", User);
            TempData["Success"] = "Booking approved.";
        }
        catch (ApiFailure ex)
        {
            TempData["Error"] = ex.Message;
        }

        return RedirectToAction(nameof(Bookings));
    }

    [HttpPost]
    public async Task<IActionResult> Reject(int id, string? reason)
    {
        if (id <= 0 || ModelState["id"]?.Errors.Count > 0)
            return BadRequest();
        if (!ModelState.IsValid || reason?.Length > 500)
        {
            TempData["Error"] = "Reason must not exceed 500 characters.";
            return RedirectToAction(nameof(Bookings));
        }

        try
        {
            await api.SendAsync(HttpMethod.Post, $"api/admin/bookings/{id}/reject", User, new { reason });
            TempData["Success"] = "Booking rejected.";
        }
        catch (ApiFailure ex)
        {
            TempData["Error"] = ex.Message;
        }

        return RedirectToAction(nameof(Bookings));
    }

    public async Task<IActionResult> Calendar(DateOnly? month)
    {
        var day = month ?? CampusTime.Today;
        if (!ModelState.IsValid || day.Year < 2 || day.Year >= 9999)
        {
            ViewBag.Error = "Choose a valid month.";
            return View(new CalendarVm(new DateOnly(CampusTime.Today.Year, CampusTime.Today.Month, 1), new()));
        }

        var first = new DateOnly(day.Year, day.Month, 1);
        var from = CampusTime.Midnight(first);
        var to = CampusTime.Midnight(first.AddMonths(1));
        var events = new List<CalendarEventDto>();
        try
        {
            events = await api.GetAsync<List<CalendarEventDto>>(ApiClient.Query("api/admin/calendar", ("from", from.ToString("O")), ("to", to.ToString("O"))), User);
            // The calendar endpoint only includes pending/approved. Supplement it with retained history.
            var all = await api.GetAsync<List<BookingDto>>("api/admin/bookings", User);
            var known = events.Select(e => e.BookingId).ToHashSet();
            events.AddRange(all.Where(b => !known.Contains(b.Id) && (b.Status is "Rejected" or "Cancelled") && CampusTime.AsUtc(b.StartTime) < to && CampusTime.AsUtc(b.EndTime) > from).Select(b => new CalendarEventDto { BookingId = b.Id, ResourceId = b.ResourceId, ResourceName = b.ResourceName, Title = b.ResourceName, Start = b.StartTime, End = b.EndTime, Status = b.Status }));
        }
        catch (ApiFailure ex)
        {
            ViewBag.Error = ex.Message;
        }

        return View(new CalendarVm(first, events));
    }
}
