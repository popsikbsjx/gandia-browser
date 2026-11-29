using System.Security.Cryptography;
using Gandia.Core.Crypto;
using Xunit;

namespace Gandia.Tests;

public class ProofOfWorkTests
{
    [Fact]
    public void GenerateToken_MeetsDifficulty()
    {
        var token = ProofOfWork.GenerateTorrent("test-node");
        var parts = token.Split(':');
        Assert.Equal(7, parts.Length);
        Assert.Equal("1", parts[0]);

        var hash = SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(token));
        Assert.True(HasLeadingZeroBits(hash, 20), "Hashcash token does not meet difficulty");
    }

    [Fact]
    public void ValidateToken_AcceptsValid()
    {
        var token = ProofOfWork.GenerateToken("node1");
        var now = DateTimeOffset.UtcNow;
        Assert.True(ProofOfWork.ValidateToken(token, "node1", now.AddMinutes(-5), now.AddMinutes(5)));
    }

    [Fact]
    public void ValidateToken_RejectsWrongResource()
    {
        var token = ProofOfWork.GenerateToken("node1");
        var now = DateTimeOffset.UtcNow;
        Assert.False(ProofOfWork.ValidateToken(token, "node2", now.AddMinutes(-5), now.AddMinutes(5)));
    }

    private static bool HasLeadingZeroBits(byte[] hash, int bits)
    {
        var fullBytes = bits / 8;
        for (var i = 0; i < fullBytes; i++)
            if (hash[i] != 0) return false;
        var remaining = bits % 8;
        if (remaining > 0 && fullBytes < hash.Length)
            if ((hash[fullBytes] & (byte)(0xFF << (8 - remaining))) != 0) return false;
        return true;
    }
}

public static class ProofOfWorkExtensions
{
    public static string GenerateTorrent(this ProofOfWork pow, string nodeId) => ProofOfWork.GenerateToken(nodeId);
}