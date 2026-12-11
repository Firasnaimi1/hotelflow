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
    private readonly UserManager<IdentityUser> _userManager;

    public AccountController(ICustomerAccountService customerAccountService, SignInManager<IdentityUser> signInManager, UserManager<IdentityUser> userManager)
    {
        _customerAccountService = customerAccountService;
        _signInManager = signInManager;
        _userManager = userManager;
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
            model.ErrorMessage = "Veuillez corriger les champs du formulaire.";
            return View(model);
        }

        if (model.Password != model.ConfirmPassword)
        {
            model.ErrorMessage = "Les mots de passe ne correspondent pas.";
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

            RegisterResult result = await _customerAccountService.RegisterAsync(request);
            if (result.Succeeded)
            {
                TempData["SuccessMessage"] = "Compte créé avec succès.";
                return RedirectToAction(nameof(Login));
            }

            model.ErrorMessage = result.Errors.Count > 0 ? string.Join(" ", result.Errors) : "Impossible de créer le compte.";
            return View(model);
        }
        catch (EmailAlreadyUsedException)
        {
            IdentityUser? existing = await _userManager.FindByEmailAsync(model.Email?.Trim() ?? string.Empty);
            model.ErrorMessage = existing is not null
                ? "Cette adresse e-mail est déjà utilisée."
                : "Impossible de créer le compte. Le mot de passe doit contenir au moins 6 caractères, une majuscule, une minuscule, un chiffre et un caractère spécial.";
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
