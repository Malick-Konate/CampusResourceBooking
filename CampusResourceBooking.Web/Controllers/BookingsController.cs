using CampusResourceBooking.Web.Models;
using CampusResourceBooking.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CampusResourceBooking.Web.Controllers;
[Authorize(Roles = "Member,Admin")]
[AutoValidateAntiforgeryToken]
public class BookingsController(IApiClient api) : Controller
{
    public async Task<IActionResult> Index(string? status)
    {
        var vm = new BookingListVm
        {
            Status = status
        };
        if (!ModelState.IsValid || (!string.IsNullOrEmpty(status) && !BookingListVm.Statuses.Contains(status)))
        {
            ViewBag.Error = "Invalid status.";
            return View(vm);
        }

        try
        {
            vm.Bookings = await api.GetAsync<List<BookingDto>>(ApiClient.Query("api/bookings/mine", ("status", status)), User);
        }
        catch (ApiFailure ex)
        {
            ViewBag.Error = ex.Message;
        }

        return View(vm);
    }

    public async Task<IActionResult> Details(int id)
    {
        if (!ModelState.IsValid || id <= 0)
            return BadRequest();
        try
        {
            return View(await api.GetAsync<BookingDto>($"api/bookings/{id}", User));
        }
        catch (ApiFailure ex)
        {
            TempData["Error"] = ex.Message;
            return RedirectToAction(nameof(Index));
        }
    }

    [HttpGet]
    public async Task<IActionResult> Create(int resourceId, DateOnly? date)
    {
        if (!ModelState.IsValid || resourceId <= 0 || date?.Year >= 9999)
            return BadRequest();
        try
        {
            ViewBag.Resource = await api.GetAsync<ResourceDto>($"api/resources/{resourceId}", User);
            var now = CampusTime.Local(DateTime.UtcNow);
            var day = date.HasValue && date.Value > CampusTime.Today && date.Value.Year < 9999 ? date.Value : CampusTime.Today;
            var start = day.ToDateTime(new TimeOnly(9, 0));
            if (start <= now)
                start = now.Date.AddHours(now.Hour + 1);
            return View(new BookingForm { ResourceId = resourceId, Start = start, End = start.AddHours(1) });
        }
        catch (ApiFailure ex)
        {
            TempData["Error"] = ex.Message;
            return RedirectToAction("Index", "Resources");
        }
    }

    [HttpPost]
    public async Task<IActionResult> Create(BookingForm form)
    {
        if (form.ResourceId <= 0 || ModelState["ResourceId"]?.Errors.Count > 0)
        {
            TempData["Error"] = "Select a valid resource.";
            return RedirectToAction("Index", "Resources");
        }

        try
        {
            ViewBag.Resource = await api.GetAsync<ResourceDto>($"api/resources/{form.ResourceId}", User);
        }
        catch (ApiFailure ex)
        {
            TempData["Error"] = ex.Message;
            return RedirectToAction("Index", "Resources");
        }

        if (!ModelState.IsValid)
            return View(form);
        try
        {
            var start = CampusTime.ToUtc(form.Start!.Value);
            var end = CampusTime.ToUtc(form.End!.Value);
            if (start <= DateTime.UtcNow)
                ModelState.AddModelError(nameof(form.Start), "Choose a future start time.");
            if (end - start < TimeSpan.FromMinutes(30) || end - start > TimeSpan.FromHours(12))
                ModelState.AddModelError(nameof(form.End), "Bookings must last between 30 minutes and 12 hours.");
            if (!ModelState.IsValid)
                return View(form);
            await api.SendAsync(HttpMethod.Post, "api/bookings", User, new { resourceId = form.ResourceId, startTime = start, endTime = end, notes = form.Notes });
            TempData["Success"] = "Booking requested. An administrator will review it.";
            return RedirectToAction(nameof(Index));
        }
        catch (ArgumentException ex)
        {
            ModelState.AddModelError("", ex.Message);
        }
        catch (ApiFailure ex)
        {
            ModelState.AddModelError("", ex.Message);
        }

        return View(form);
    }

    [HttpPost]
    public async Task<IActionResult> Cancel(int id)
    {
        if (!ModelState.IsValid || id <= 0)
            return BadRequest();
        try
        {
            await api.SendAsync(HttpMethod.Delete, $"api/bookings/{id}", User);
            TempData["Success"] = "Booking cancelled.";
        }
        catch (ApiFailure ex)
        {
            TempData["Error"] = ex.Message;
        }

        return RedirectToAction(nameof(Index));
    }
}
