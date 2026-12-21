using Microsoft.Extensions.Caching.Memory;

namespace RpsGame.Game;

public sealed record Round(string[] Moves, int ComputerMove, byte[] Key, string Hmac);

public sealed class RoundStore(IMemoryCache cache)
{
    public (Guid Id, Round Round) Start(string[] moves)
    {
        int computerMove = FairPlay.RandomMove(moves.Length);
        byte[] key = FairPlay.NewKey();
        string hmac = FairPlay.Hmac(key, moves[computerMove]);
        var round = new Round(moves, computerMove, key, hmac);
        var id = Guid.NewGuid();
        cache.Set(id, round, TimeSpan.FromMinutes(30));   // forgotten after 30 min
        return (id, round);
    }

    // Get the round and delete it, so each round can be played only once
    public Round? Take(Guid id)
    {
        if (!cache.TryGetValue(id, out Round? round)) return null;
        cache.Remove(id);
        return round;
    }
}