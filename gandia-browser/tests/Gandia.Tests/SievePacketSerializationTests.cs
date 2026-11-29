using System.Text.Json;
using Gandia.Core.Models;
using Xunit;

namespace Gandia.Tests;

public class SievePacketSerializationTests
{
    [Fact]
    public void SerializeDeserialize_SievePacket_RoundTrip()
    {
        var packet = new SievePacket
        {
            Version = 1,
            Type = PacketType.HttpRequest,
            SessionId = "abc123",
            Nonce = "nonce456",
            ProofOfWork = "pow:token",
            Payload = System.Text.Encoding.UTF8.GetBytes("{\"method\":\"GET\"}")
        };

        var json = JsonSerializer.Serialize(packet, SievePacketContext.Default.SievePacket);
        var back = JsonSerializer.Deserialize(json, SievePacketContext.Default.SievePacket);

        Assert.NotNull(back);
        Assert.Equal(packet.Version, back.Version);
        Assert.Equal(packet.Type, back.Type);
        Assert.Equal(packet.SessionId, back.SessionId);
        Assert.Equal(packet.Payload, back.Payload);
    }

    [Fact]
    public void SieveRequest_SerializeRoundTrip()
    {
        var req = new SieveRequest
        {
            Method = "GET",
            Scheme = "https",
            Host = "example.com",
            Path = "/",
            Query = "?q=1",
            Headers = new Dictionary<string, string> { { "Accept", "text/html" } },
            BodyBase64Url = ""
        };

        var json = JsonSerializer.Serialize(req, SievePacketContext.Default.SieveRequest);
        var back = JsonSerializer.Deserialize(json, SievePacketContext.Default.SieveRequest);

        Assert.NotNull(back);
        Assert.Equal(req.Method, back.Method);
        Assert.Equal(req.Host, back.Host);
        Assert.Equal("text/html", back.Headers["Accept"]);
    }
}