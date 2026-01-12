using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using GaltaAgenda.Models;

namespace GaltaAgenda.Controllers;

public class AccountController : Controller
{
    private readonly SignInManager<ApplicationUser> _signInManager;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly ILogger<AccountController> _logger;

    public AccountController(
        SignInManager<ApplicationUser> signInManager,
        UserManager<ApplicationUser> userManager,
        ILogger<AccountController> logger)
    {
        _signInManager = signInManager;
        _userManager = userManager;
        _logger = logger;
    }

    [HttpGet]
    public IActionResult Login(string? returnUrl = null)
    {
        ViewData["ReturnUrl"] = returnUrl;
        return View();
    }

    [HttpPost]
    public IActionResult ExternalLogin(string provider, string? returnUrl = null)
    {
        var redirectUrl = Url.Action(nameof(ExternalLoginCallback), "Account", new { returnUrl });
        var properties = _signInManager.ConfigureExternalAuthenticationProperties(provider, redirectUrl);
        return Challenge(properties, provider);
    }

    [HttpGet]
    public async Task<IActionResult> ExternalLoginCallback(string? returnUrl = null, string? remoteError = null)
    {
        returnUrl ??= Url.Content("~/");

        if (remoteError != null)
        {
            TempData["Error"] = $"Error del proveedor externo: {remoteError}";
            return RedirectToAction(nameof(Login));
        }

        var info = await _signInManager.GetExternalLoginInfoAsync();
        if (info == null)
        {
            TempData["Error"] = "Error al cargar información de login externo.";
            return RedirectToAction(nameof(Login));
        }

        // Intentar login con cuenta externa existente
        var result = await _signInManager.ExternalLoginSignInAsync(
            info.LoginProvider, 
            info.ProviderKey, 
            isPersistent: true, 
            bypassTwoFactor: true);

        if (result.Succeeded)
        {
            _logger.LogInformation("{Name} inició sesión con {LoginProvider}.", 
                info.Principal.Identity?.Name, info.LoginProvider);
            
            // Guardar tokens para Google Calendar
            await GuardarTokensAsync(info);
            
            return LocalRedirect(returnUrl);
        }

        // Si el usuario no existe, crearlo
        var email = info.Principal.FindFirstValue(ClaimTypes.Email);
        var nombre = info.Principal.FindFirstValue(ClaimTypes.GivenName);
        var apellido = info.Principal.FindFirstValue(ClaimTypes.Surname);

        if (email == null)
        {
            TempData["Error"] = "No se pudo obtener el email de tu cuenta.";
            return RedirectToAction(nameof(Login));
        }

        // Verificar si ya existe un usuario con ese email
        var existingUser = await _userManager.FindByEmailAsync(email);
        if (existingUser != null)
        {
            // Vincular el login externo al usuario existente
            var addLoginResult = await _userManager.AddLoginAsync(existingUser, info);
            if (addLoginResult.Succeeded)
            {
                await _signInManager.SignInAsync(existingUser, isPersistent: true);
                await GuardarTokensAsync(info);
                return LocalRedirect(returnUrl);
            }
        }

        // Crear nuevo usuario
        var user = new ApplicationUser
        {
            UserName = email,
            Email = email,
            Nombre = nombre ?? "",
            Apellido = apellido ?? "",
            EmailConfirmed = true
        };

        var createResult = await _userManager.CreateAsync(user);
        if (createResult.Succeeded)
        {
            await _userManager.AddLoginAsync(user, info);
            await _userManager.AddToRoleAsync(user, "User");
            await _signInManager.SignInAsync(user, isPersistent: true);
            await GuardarTokensAsync(info);

            _logger.LogInformation("Usuario {Email} creado con {LoginProvider}.", email, info.LoginProvider);
            return LocalRedirect(returnUrl);
        }

        foreach (var error in createResult.Errors)
        {
            _logger.LogError("Error al crear usuario: {Error}", error.Description);
        }

        TempData["Error"] = "Error al crear la cuenta.";
        return RedirectToAction(nameof(Login));
    }

    private async Task GuardarTokensAsync(ExternalLoginInfo info)
    {
        // Guardar access token en la sesión para usarlo con Google Calendar
        var accessToken = info.AuthenticationTokens?.FirstOrDefault(t => t.Name == "access_token")?.Value;
        if (accessToken != null)
        {
            HttpContext.Session.SetString("GoogleAccessToken", accessToken);
        }
    }

    [HttpPost]
    public async Task<IActionResult> Logout()
    {
        await _signInManager.SignOutAsync();
        HttpContext.Session.Clear();
        return RedirectToAction("Index", "Home");
    }

    public IActionResult AccessDenied()
    {
        return View();
    }
}
