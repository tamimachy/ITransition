namespace Task5.Models;

public class AppUser
{
    public Guid Id { get; set; }
    public string Name { get; set; } = "";
    public string Email { get; set; } = "";
    public string PasswordHash { get; set; } = "";
    public bool IsBlocked { get; set; }
    public bool IsEmailConfirmed { get; set; }
    public string ConfirmationToken { get; set; } = "";
    public DateTime RegisteredAt { get; set; }
    public DateTime? LastLoginAt { get; set; }
    public DateTime? LastSeenAt { get; set; }
    public string? JobTitle { get; set; }
    public List<UserActivity> Activities { get; set; } = [];

    public string Status => IsBlocked ? "Blocked" : IsEmailConfirmed ? "Active" : "Unverified";

    // Requests per day for the last 7 days, oldest first.
    public int[] GetWeek()
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        return Enumerable.Range(0, 7)
            .Select(i => Activities.FirstOrDefault(a => a.Day == today.AddDays(i - 6))?.Count ?? 0)
            .ToArray();
    }
}