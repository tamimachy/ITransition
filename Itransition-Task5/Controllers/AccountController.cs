using System.Security.Claims;
using System.Security.Cryptography;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Task5.Data;
using Task5.Models;
using Task5.Services;

namespace Task5.Controllers;

[AllowAnonymous]
public class AccountController(AppDbContext db, IPasswordHasher<AppUser> hasher, EmailQueue emails) : Controller
{
    [HttpGet]
    public IActionResult Register() => View(new RegisterViewModel());

    [HttpPost]
    public async Task<IActionResult> Register(RegisterViewModel model)
    {
        if (!ModelState.IsValid) return View(model);

        var user = CreateUser(model);
        db.Users.Add(user);
        try
        {
            await db.SaveChangesAsync();
        }
        catch (DbUpdateException ex) when (IsDuplicateEmail(ex))
        {
            ModelState.AddModelError(nameof(model.Email), "This e-mail is already registered.");
            return View(model);
        }

        QueueConfirmation(user);
        TempData["Success"] = "You are registered and can sign in now. We are sending you a confirmation e-mail.";
        return RedirectToAction(nameof(Login));
    }

        [HttpGet]
    public IActionResult Login(string? reason, string? returnUrl)
    {
        if (User.Identity?.IsAuthenticated == true)
        {
            if (TempData.Peek("Success") is null && TempData.Peek("Error") is null)
                TempData["Success"] = "You are already signed in.";
            return RedirectToAction("Index", "Users");
        }

        if (reason == "blocked") ViewData["Error"] = "Your account is blocked, so you were signed out.";
        else if (reason == "deleted") ViewData["Error"] = "Your account was deleted, so you were signed out.";
        else if (returnUrl is not null) ViewData["Info"] = "Please sign in to see this page.";
        return View(new LoginViewModel());
    }

    [HttpPost]
    public async Task<IActionResult> Login(LoginViewModel model)
    {
        if (!ModelState.IsValid) return View(model);

        var email = NormalizeEmail(model.Email);
        var user = await db.Users.FirstOrDefaultAsync(u => u.Email == email);
        if (user is null || !IsPasswordCorrect(user, model.Password))
            return LoginError(model, "Wrong e-mail or password.");
        if (user.IsBlocked)
            return LoginError(model, "Your account is blocked.");

        user.LastLoginAt = DateTime.UtcNow;
        await db.SaveChangesAsync();
        await SignInAsync(user, model.RememberMe);
        return RedirectToAction("Index", "Users");
    }

    [HttpPost]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync();
        return RedirectToAction(nameof(Login));
    }

    [HttpGet]
    public async Task<IActionResult> Confirm(string? token)
    {
        var user = string.IsNullOrEmpty(token)
            ? null
            : await db.Users.FirstOrDefaultAsync(u => u.ConfirmationToken == token);
        if (user is null)
        {
            TempData["Error"] = "This confirmation link is not valid.";
            return RedirectToAction(nameof(Login));
        }

        user.IsEmailConfirmed = true;
        await db.SaveChangesAsync();
        TempData["Success"] = "Your e-mail is confirmed.";
        return RedirectToAction(nameof(Login));
    }

    public IActionResult Error() => View();    [IgnoreAntiforgeryToken]
    public IActionResult Error(int code = 500)
    {
        ViewData["Message"] = code switch
        {
            404 => "This page does not exist. Check the address.",
            400 => "The page was out of date, so your request was not processed. Please open it again and retry.",
            _ => "Your request was not processed because of a server error. Please try again."
        };
        return View();
    }
    private AppUser CreateUser(RegisterViewModel model)
    {
        var user = new AppUser
        {
            Id = Guid.NewGuid(),
            Name = model.Name.Trim(),
            Email = NormalizeEmail(model.Email),
            JobTitle = string.IsNullOrWhiteSpace(model.JobTitle) ? null : model.JobTitle.Trim(),
            ConfirmationToken = Convert.ToHexString(RandomNumberGenerator.GetBytes(32)),
            RegisteredAt = DateTime.UtcNow
        };
        user.PasswordHash = hasher.HashPassword(user, model.Password);
        return user;
    }

    private void QueueConfirmation(AppUser user)
    {
        var link = Url.Action(nameof(Confirm), "Account", new { token = user.ConfirmationToken }, Request.Scheme)!;
        emails.Add(new EmailMessage(user.Email, user.Name, link));
    }

    private Task SignInAsync(AppUser user, bool rememberMe)
    {
        Claim[] claims = [new(ClaimTypes.NameIdentifier, user.Id.ToString()), new(ClaimTypes.Name, user.Name)];
        var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
        return HttpContext.SignInAsync(
            new ClaimsPrincipal(identity), new AuthenticationProperties { IsPersistent = rememberMe });
    }

    private bool IsPasswordCorrect(AppUser user, string password) =>
        hasher.VerifyHashedPassword(user, user.PasswordHash, password) != PasswordVerificationResult.Failed;

    private ViewResult LoginError(LoginViewModel model, string message)
    {
        ViewData["Error"] = message;
        return View(nameof(Login), model);
    }

    private static string NormalizeEmail(string email) => email.Trim().ToLowerInvariant();

    private static bool IsDuplicateEmail(DbUpdateException ex) =>
        ex.InnerException is PostgresException
        {
            SqlState: PostgresErrorCodes.UniqueViolation,
            ConstraintName: AppDbContext.EmailIndex
        };
}