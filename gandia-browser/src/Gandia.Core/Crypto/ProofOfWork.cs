using System.Security.Cryptography;
using System.Text;

namespace Gandia.Core.Crypto;

/// <summary>
/// Реализация Hashcash Proof-of-Work для рукопожатия с NoAuth-узлом без аккаунтов.
/// Защита от спама/DDoS: клиент должен предоставить токен, SHA-256 которого
/// содержит не менее <see cref="DifficultyBits"/> ведущих нулевых битов.
/// </summary>
public static class ProofOfWork
{
    private const int DifficultyBits = 20;
    private const string Version = "1";
    private const string Resource = "gandia-sieve";

    public static string GenerateToken(string resourceExtension)
    {
        var date = DateTimeOffset.UtcNow.ToString("yyyyMMdd");
        var rand = RandomNumberGenerator.GetInt32(int.MaxValue).ToString("X8");

        var prefix = $"{Version}:{DifficultyBits}:{date}:{Resource}:{resourceExtension}:{rand}";
        var counter = 0;

        while (true)
        {
            var candidate = $"{prefix}:{counter}";
            var hash = SHA256.HashData(Encoding.UTF8.GetBytes(candidate));
            if (HasLeadingZeroBits(hash, DifficultyBits))
                return candidate;
            counter++;
        }
    }

    public static bool ValidateToken(string token, string expectedResourceExtension, DateTimeOffset notBefore, DateTimeOffset notAfter)
    {
        if (string.IsNullOrEmpty(token))
            return false;

        var parts = token.Split(':');
        if (parts.Length != 7)
            return false;

        if (parts[0] != Version)
            return false;
        if (!int.TryParse(parts[1], out var bits) || bits < DifficultyBits)
            return false;
        if (!DateTimeOffset.TryParseExact(parts[2], "yyyyMMdd", null, System.Globalization.DateTimeStyles.None, out var tokenDate))
            return false;
        if (tokenDate < notBefore.Date || tokenDate > notAfter.Date)
            return false;
        if (parts[3] != Resource)
            return false;
        if (parts[4] != expectedResourceExtension)
            return false;

        var hash = SHA256.HashData(Encoding.UTF8.GetBytes(token));
        return HasLeadingZeroBits(hash, bits);
    }

    private static bool HasLeadingZeroBits(ReadOnlySpan<byte> hash, int bits)
    {
        var fullBytes = bits / 8;
        for (var i = 0; i < fullBytes; i++)
        {
            if (hash[i] != 0)
                return false;
        }

        var remainingBits = bits % 8;
        if (remainingBits > 0)
        {
            var mask = (byte)(0xFF << (8 - remainingBits));
            if (fullBytes < hash.Length && (hash[fullBytes] & mask) != 0)
                return false;
        }

        return true;
    }
}