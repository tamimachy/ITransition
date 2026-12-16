using System.IO.Compression;
using System.Numerics;
using System.Security.Cryptography;
using Org.BouncyCastle.Crypto.Digests;

if (args.Length != 2)
{
    Console.Error.WriteLine("Usage: Task02 <zip-file> <email>");
    return;
}

string zipPath = args[0];
string email = args[1].ToLowerInvariant();

using var archive = ZipFile.OpenRead(zipPath);

var results = new List<(string Hash, BigInteger Key)>();

var entries = archive.Entries
    .Where(e => !string.IsNullOrEmpty(e.Name))
    .ToList();

if (entries.Count != 256)
{
    Console.Error.WriteLine($"Expected 256 files, found {entries.Count}.");
    return;
}

foreach (var entry in entries)
{
    using var input = entry.Open();
    using var memory = new MemoryStream();

    input.CopyTo(memory);

    byte[] hashBytes = ComputeSha3_256(memory.ToArray());

    string hash = Convert.ToHexString(hashBytes)
        .ToLowerInvariant();

    BigInteger key = BigInteger.One;

    foreach (char c in hash)
    {
        int digit = c <= '9'
            ? c - '0'
            : c - 'a' + 10;

        key *= digit + 1;
    }

    results.Add((hash, key));
}

var sortedHashes = results
    .OrderBy(x => x.Key)
    .Select(x => x.Hash);

string combined = string.Concat(sortedHashes) + email;

byte[] finalBytes = System.Text.Encoding.UTF8.GetBytes(combined);

string answer = Convert.ToHexString(
    ComputeSha3_256(finalBytes)
).ToLowerInvariant();

Console.WriteLine(answer);

static byte[] ComputeSha3_256(byte[] data)
{
    var digest = new Sha3Digest(256);

    digest.BlockUpdate(data, 0, data.Length);

    byte[] hash = new byte[digest.GetDigestSize()];

    digest.DoFinal(hash, 0);

    return hash;
}
