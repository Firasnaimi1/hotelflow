using Hotel.Core.Abstractions;
using Hotel.Core.Exceptions;
using Hotel.Core.Models.Accounts;
using Hotel.Web.ViewModels.Account;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace Hotel.Web.Controllers;

public sealed class AccountController : Controller
{
    private readonly ICustomerAccountService _customerAccountService;
    private readonly SignInManager<IdentityUser> _signInManager;

    public AccountController(ICustomerAccountService customerAccountService, SignInManager<IdentityUser> signInManager)
    {
        _customerAccountService = customerAccountService;
        _signInManager = signInManager;
    }

    [HttpGet]
    [AllowAnonymous]
    public IActionResult Login()
    {
        return View(new LoginViewModel());
    }

    [HttpPost]
    [AllowAnonymous]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginViewModel model, string? returnUrl)
    {
        if (!ModelState.IsValid)
        {
            model.ErrorMessage = "Identifiants invalides.";
            return View(model);
        }

        Microsoft.AspNetCore.Identity.SignInResult result = await _signInManager.PasswordSignInAsync(model.Email, model.Password, model.RememberMe, lockoutOnFailure: false);
        if (result.Succeeded)
        {
            if (!string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl))
            {
                return Redirect(returnUrl);
            }

            return RedirectToAction("Index", "Home");
        }

        model.ErrorMessage = "Identifiants invalides.";
        return View(model);
    }

    [HttpGet]
    [AllowAnonymous]
    public IActionResult Register()
    {
        return View(new RegisterViewModel());
    }

    [HttpPost]
    [AllowAnonymous]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(RegisterViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        if (model.Password != model.ConfirmPassword)
        {
            model.ErrorMessage = "Identifiants invalides.";
            return View(model);
        }

        try
        {
            RegisterRequest request = new()
            {
                Email = model.Email,
                Password = model.Password,
                FirstName = model.FirstName,
                LastName = model.LastName,
                Phone = model.Phone
            };

            await _customerAccountService.RegisterAsync(request);
            TempData["SuccessMessage"] = "Compte créé avec succès.";
            return RedirectToAction(nameof(Login));
        }
        catch (EmailAlreadyUsedException)
        {
            model.ErrorMessage = "Identifiants invalides.";
            return View(model);
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await _signInManager.SignOutAsync();
        return Redirect("/");
    }
}
