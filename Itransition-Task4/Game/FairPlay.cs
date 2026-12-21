using System.Security.Cryptography;
using System.Text;

namespace RpsGame.Game;

public static class FairPlay
{
    public static byte[] NewKey() => RandomNumberGenerator.GetBytes(32);   // 256-bit secret

    public static int RandomMove(int moveCount) => RandomNumberGenerator.GetInt32(moveCount);

    public static string Hmac(byte[] key, string message) =>
        Convert.ToHexString(HMACSHA256.HashData(key, Encoding.UTF8.GetBytes(message))).ToLowerInvariant();

    public static string ToHex(byte[] bytes) => Convert.ToHexString(bytes).ToLowerInvariant();
}