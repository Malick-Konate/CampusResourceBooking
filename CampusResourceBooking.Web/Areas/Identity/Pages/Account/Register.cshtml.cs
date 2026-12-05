using System.ComponentModel.DataAnnotations;
using CampusResourceBooking.Web.Data;
using CampusResourceBooking.Web.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace CampusResourceBooking.Web.Areas.Identity.Pages.Account;
[AllowAnonymous]
public class RegisterModel(UserManager<ApplicationUser> users, ApplicationIdentityDbContext database, ILogger<RegisterModel> logger) : PageModel
{
    [BindProperty]
    public InputModel Input { get; set; } = new();

    public class InputModel
    {
        [Required, StringLength(200, MinimumLength = 2), Display(Name = "Full name")]
        public string FullName { get; set; } = "";

        [Required, EmailAddress, StringLength(256)]
        public string Email { get; set; } = "";

        [Required, StringLength(128, MinimumLength = 8), DataType(DataType.Password)]
        public string Password { get; set; } = "";

        [Required, DataType(DataType.Password), Compare(nameof(Password)), Display(Name = "Confirm password")]
        public string ConfirmPassword { get; set; } = "";
    }

    public void OnGet()
    {
    }

    public async Task<IActionResult> OnPostAsync()
    {
        if (!ModelState.IsValid)
            return Page();
        var email = Input.Email.Trim();
        var name = Input.FullName.Trim();
        if (name.Length < 2)
        {
            ModelState.AddModelError("Input.FullName", "Enter a valid full name.");
            return Page();
        }

        if (IdentitySeeder.ReservedEmails.Contains(email, StringComparer.OrdinalIgnoreCase))
        {
            ModelState.AddModelError("Input.Email", "This email is reserved.");
            return Page();
        }

        await using var transaction = await database.Database.BeginTransactionAsync();
        var user = new ApplicationUser
        {
            UserName = email,
            Email = email,
            FullName = name,
            LockoutEnabled = true
        };
        var result = await users.CreateAsync(user, Input.Password);
        if (result.Succeeded)
            result = await users.AddToRoleAsync(user, "Member");
        if (!result.Succeeded)
        {
            foreach (var error in result.Errors)
                ModelState.AddModelError(string.Empty, error.Description);
            return Page();
        }

        await transaction.CommitAsync();
        logger.LogInformation("New member registered");
        TempData["Success"] = "Your account has been created. You can now log in.";
        return RedirectToPage("./Login");
    }
}
