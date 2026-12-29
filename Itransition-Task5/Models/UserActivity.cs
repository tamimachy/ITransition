namespace Task5.Models;

// How many requests one user made on one day.
public class UserActivity
{
    public Guid UserId { get; set; }
    public DateOnly Day { get; set; }
    public int Count { get; set; }
}