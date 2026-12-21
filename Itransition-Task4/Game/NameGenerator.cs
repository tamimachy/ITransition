using System.Security.Cryptography;

namespace RpsGame.Game;

public static class NameGenerator
{
    private static readonly string[] Names =
    [
        "Osiris", "Anubis", "Thor", "Odin", "Loki", "Zeus", "Athena", "Hades", "Kali", "Amaterasu",
        "Fire", "Water", "Earth", "Air", "Lightning", "Ice", "Storm", "Lava", "Comet", "Eclipse",
        "Dragon", "Wolf", "Tiger", "Eagle", "Shark", "Cobra", "Scorpion", "Lizard", "Phoenix", "Kraken",
        "Sword", "Shield", "Hammer", "Axe", "Laser", "Magnet", "Rocket", "Crown", "Anvil", "Bomb",
        "Spock", "Borg", "Robot", "Alien", "Wizard", "Ninja", "Pirate", "Viking", "Titan", "Black Hole"
    ];

    public static string[] Generate(int count, IEnumerable<string>? exclude)
    {
        var taken = new HashSet<string>(exclude ?? [], StringComparer.OrdinalIgnoreCase);
        var available = Names.Where(n => !taken.Contains(n)).ToArray();
        RandomNumberGenerator.Shuffle(available.AsSpan());
        return available.Take(Math.Clamp(count, 1, 20)).ToArray();
    }
}