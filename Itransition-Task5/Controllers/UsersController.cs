using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Task5.Data;
using Task5.Models;

namespace Task5.Controllers;

[Authorize]
public class UsersController(AppDbContext db) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var weekStart = DateOnly.FromDateTime(DateTime.UtcNow).AddDays(-6);
        var users = await db.Users.AsNoTracking()
            .Include(u => u.Activities.Where(a => a.Day >= weekStart))
            .OrderByDescending(u => u.LastSeenAt != null)
            .ThenByDescending(u => u.LastSeenAt)
            .ThenBy(u => u.Email)
            .ToListAsync();
        return View(users);
    }

    [HttpPost]
    public async Task<IActionResult> Block(Guid[] ids) =>
        Done("blocked", await SetBlockedAsync(ids, true));

    [HttpPost]
    public async Task<IActionResult> Unblock(Guid[] ids) =>
        Done("unblocked", await SetBlockedAsync(ids, false));

    [HttpPost]
    public async Task<IActionResult> Delete(Guid[] ids) =>
        Done("deleted", await Selected(ids).ExecuteDeleteAsync());

    [HttpPost]
    public async Task<IActionResult> DeleteUnverified() =>
        Done("deleted", await db.Users.Where(u => !u.IsEmailConfirmed && !u.IsBlocked).ExecuteDeleteAsync());

    private IQueryable<AppUser> Selected(Guid[] ids) => db.Users.Where(u => ids.Contains(u.Id));

    private Task<int> SetBlockedAsync(Guid[] ids, bool blocked) =>
        Selected(ids).ExecuteUpdateAsync(s => s.SetProperty(u => u.IsBlocked, blocked));

    private RedirectToActionResult Done(string action, int count)
    {
        TempData[count > 0 ? "Success" : "Error"] = $"Users {action}: {count}.";
        return RedirectToAction(nameof(Index));
    }
}