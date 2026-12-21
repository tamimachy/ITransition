namespace RpsGame.Game;

public static class MoveSet
{
    public const int MaxMoves = 25;
    public const int MaxNameLength = 24;

    public static bool TryValidate(string[]? moves, out string[] clean, out string error)
    {
        clean = [];
        error = "";
        if (moves is null || moves.Length < 3) { error = "You need at least 3 moves."; return false; }
        if (moves.Length % 2 == 0) { error = "The number of moves must be odd."; return false; }
        if (moves.Length > MaxMoves) { error = $"At most {MaxMoves} moves are allowed."; return false; }

        clean = moves.Select(m => (m ?? "").Trim()).ToArray();
        if (clean.Any(string.IsNullOrEmpty)) { error = "Every move needs a name."; return false; }
        if (clean.Any(m => m.Length > MaxNameLength)) { error = $"Names can be at most {MaxNameLength} characters."; return false; }
        if (clean.Distinct(StringComparer.OrdinalIgnoreCase).Count() != clean.Length) { error = "Move names must be unique."; return false; }
        return true;
    }
}