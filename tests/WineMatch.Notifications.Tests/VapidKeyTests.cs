using System.Buffers.Text;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using WineMatch.Notifications.Models;

namespace WineMatch.Notifications.Tests;

public sealed class VapidKeyTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 1, 10, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Authorization_IsAnEs256TokenForThePushServiceOrigin()
    {
        var key = VapidKey.Generate(Now);

        var header = key.CreateAuthorization(new Uri("https://fcm.googleapis.com/fcm/send/abc"), "mailto:no-reply@example.com", Now.AddHours(12));

        Assert.StartsWith("vapid t=", header, StringComparison.Ordinal);
        var parts = header["vapid t=".Length..].Split(", k=");
        Assert.Equal(key.PublicKeyBase64Url, parts[1]);
        var token = parts[0].Split('.');
        using var verifier = ECDsa.Create(new ECParameters
        {
            Curve = ECCurve.NamedCurves.nistP256,
            Q = new ECPoint { X = key.PublicKey[1..33], Y = key.PublicKey[33..] },
        });
        Assert.True(verifier.VerifyData(Encoding.ASCII.GetBytes(token[0] + "." + token[1]), Base64Url.DecodeFromChars(token[2]), HashAlgorithmName.SHA256));
        using var claims = JsonDocument.Parse(Base64Url.DecodeFromChars(token[1]));
        Assert.Equal("https://fcm.googleapis.com", claims.RootElement.GetProperty("aud").GetString());
        Assert.Equal(Now.AddHours(12).ToUnixTimeSeconds(), claims.RootElement.GetProperty("exp").GetInt64());
        Assert.Equal("mailto:no-reply@example.com", claims.RootElement.GetProperty("sub").GetString());
        using var head = JsonDocument.Parse(Base64Url.DecodeFromChars(token[0]));
        Assert.Equal("ES256", head.RootElement.GetProperty("alg").GetString());
    }

    [Fact]
    public void PublicKey_IsAnUncompressedP256Point()
    {
        var key = VapidKey.Generate(Now);

        Assert.Equal(65, key.PublicKey.Length);
        Assert.Equal(0x04, key.PublicKey[0]);
        Assert.Equal(32, key.PrivateKey.Length);
    }
}
