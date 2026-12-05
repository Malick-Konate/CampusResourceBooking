using CampusResourceBooking.Web.Models;
using CampusResourceBooking.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CampusResourceBooking.Web.Controllers;
[Authorize(Roles = "Member,Admin")]
public class ResourcesController(IApiClient api, IAvailabilityService availability) : Controller
{
    public async Task<IActionResult> Index(string? search, string? category, DateOnly? date)
    {
        var vm = new ResourceListVm
        {
            Search = search,
            Category = category,
            Date = date
        };
        if (!ModelState.IsValid)
        {
            ViewBag.Error = "Enter a valid date.";
            return View(vm);
        }

        try
        {
            vm.Categories = await api.GetAsync<List<string>>("api/resources/categories", User);
            var resources = await api.GetAsync<List<ResourceDto>>(ApiClient.Query("api/resources", ("search", search), ("category", category)), User);
            if (date.HasValue)
            {
                if (date.Value < CampusTime.Today || date.Value.Year >= 9999)
                {
                    ViewBag.Error = "Choose a valid date today or later.";
                    return View(vm);
                }

                foreach (var resource in resources)
                {
                    var slots = await availability.GetAsync(resource.Id, date.Value, User);
                    if (slots.Free.Any(s => s.End - (s.Start > DateTime.UtcNow ? s.Start : DateTime.UtcNow) >= TimeSpan.FromMinutes(30)))
                        vm.Resources.Add(resource);
                }
            }
            else
                vm.Resources = resources;
        }
        catch (ApiFailure ex)
        {
            ViewBag.Error = ex.Message;
        }

        return View(vm);
    }

    public async Task<IActionResult> Details(int id, DateOnly? date)
    {
        if (!ModelState.IsValid || id <= 0 || (date?.Year is < 2 or >= 9999))
        {
            TempData["Error"] = "Choose a valid date.";
            return RedirectToAction(nameof(Index));
        }

        try
        {
            var day = date ?? CampusTime.Today;
            var resource = await api.GetAsync<ResourceDto>($"api/resources/{id}", User);
            var slots = await availability.GetAsync(id, day, User);
            return View(new ResourceDetailsVm(resource, day, slots.Free, slots.Busy));
        }
        catch (ApiFailure ex)
        {
            TempData["Error"] = ex.Message;
            return RedirectToAction(nameof(Index));
        }
    }
}
