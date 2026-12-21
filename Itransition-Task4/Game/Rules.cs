namespace RpsGame.Game;

public enum Outcome { Draw, Win, Lose }

public static class Rules
{
    // Result for the player who chose "me" against "other"
    public static Outcome Play(int moveCount, int me, int other)
    {
        int distance = ((other - me) % moveCount + moveCount) % moveCount;
        if (distance == 0) return Outcome.Draw;
        return distance <= moveCount / 2 ? Outcome.Lose : Outcome.Win;
    }

    // Moves that "move" beats
    public static IEnumerable<int> Beats(int moveCount, int move) =>
        Enumerable.Range(0, moveCount).Where(j => Play(moveCount, move, j) == Outcome.Win);

    // Moves that beat "move"
    public static IEnumerable<int> BeatenBy(int moveCount, int move) =>
        Enumerable.Range(0, moveCount).Where(j => Play(moveCount, move, j) == Outcome.Lose);
}