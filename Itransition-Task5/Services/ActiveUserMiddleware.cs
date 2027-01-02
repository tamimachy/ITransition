using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using Task5.Data;

namespace Task5.Services;

public class ActiveUserMiddleware(RequestDelegate next)
{
    public async Task InvokeAsync(HttpContext context, AppDbContext db)
    {
        var isPublic = context.GetEndpoint()?.Metadata.GetMetadata<IAllowAnonymous>() is not null;
        var isLoggedIn = context.User.Identity?.IsAuthenticated == true;

        if (!isPublic && isLoggedIn && !await CheckAndRecordAsync(context.User, db))
        {
            var reason = await GetReasonAsync(context.User, db);
            await context.SignOutAsync();
            context.Response.Redirect($"/login?reason={reason}");
            return;
        }

        await next(context);
    }

    private static async Task<string> GetReasonAsync(ClaimsPrincipal principal, AppDbContext db) =>
        Guid.TryParse(principal.FindFirstValue(ClaimTypes.NameIdentifier), out var id)
        && await db.Users.AnyAsync(u => u.Id == id) ? "blocked" : "deleted";

    // Updates "last seen" only for an existing, non-blocked user. No updated row means no access.
    
    private static async Task<bool> CheckAndRecordAsync(ClaimsPrincipal principal, AppDbContext db)
    {
        if (!Guid.TryParse(principal.FindFirstValue(ClaimTypes.NameIdentifier), out var id)) return false;

        var now = DateTime.UtcNow;
        var updated = await db.Users.Where(u => u.Id == id && !u.IsBlocked)
            .ExecuteUpdateAsync(s => s.SetProperty(u => u.LastSeenAt, now));
        if (updated == 0) return false;

        await AddActivityAsync(id, DateOnly.FromDateTime(now), db);
        return true;
    }

    // Adds today's row, or increases its counter if the row already exists.
    private static Task AddActivityAsync(Guid id, DateOnly day, AppDbContext db) =>
        db.Database.ExecuteSqlAsync($"""
            INSERT INTO "UserActivities" ("UserId", "Day", "Count")
            SELECT "Id", {day}, 1 FROM "Users" WHERE "Id" = {id}
            ON CONFLICT ("UserId", "Day") DO UPDATE SET "Count" = "UserActivities"."Count" + 1
            """);
}