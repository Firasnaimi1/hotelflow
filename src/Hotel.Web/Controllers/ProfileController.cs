using System.Security.Claims;
using Hotel.Core.Abstractions;
using Hotel.Core.Models.Accounts;
using Hotel.Web.ViewModels.Profile;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Hotel.Web.Controllers;

[Authorize]
public sealed class ProfileController : Controller
{
    private readonly ICustomerAccountService _customerAccountService;

    public ProfileController(ICustomerAccountService customerAccountService)
    {
        _customerAccountService = customerAccountService;
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        string? identityUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(identityUserId))
        {
            return Challenge();
        }

        CustomerProfile? profile = await _customerAccountService.GetProfileAsync(identityUserId);
        if (profile is null)
        {
            return NotFound();
        }

        ProfileViewModel model = new()
        {
            CustomerId = profile.CustomerId,
            Email = profile.Email,
            FirstName = profile.FirstName,
            LastName = profile.LastName,
            Phone = profile.Phone
        };

        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> Edit()
    {
        string? identityUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(identityUserId))
        {
            return Challenge();
        }

        CustomerProfile? profile = await _customerAccountService.GetProfileAsync(identityUserId);
        if (profile is null)
        {
            return NotFound();
        }

        ProfileViewModel model = new()
        {
            CustomerId = profile.CustomerId,
            Email = profile.Email,
            FirstName = profile.FirstName,
            LastName = profile.LastName,
            Phone = profile.Phone
        };

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(ProfileViewModel model)
    {
        string? identityUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(identityUserId))
        {
            return Challenge();
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        try
        {
            UpdateProfileRequest request = new()
            {
                FirstName = model.FirstName,
                LastName = model.LastName,
                Phone = model.Phone
            };

            await _customerAccountService.UpdateProfileAsync(identityUserId, request);
            return RedirectToAction(nameof(Index));
        }
        catch (Exception)
        {
            model.ErrorMessage = "Une erreur est survenue.";
            return View(model);
        }
    }
}
