using System.Buffers.Text;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace WineMatch.Notifications.Models;

/// <summary>
/// The server's VAPID key pair (RFC 8292), P-256. Generated once and kept in the database: a new key would
/// invalidate every browser subscription. It signs a short JWT for each push service.
/// </summary>
public sealed record VapidKey
{
    public const int SingletonId = 1;
    private const int CoordinateLength = 32;

    public required int Id { get; init; }

    /// <summary>Uncompressed point: 0x04 || X || Y (65 bytes).</summary>
    public required byte[] PublicKey { get; init; }

    public required byte[] PrivateKey { get; init; }

    public required DateTimeOffset CreatedAt { get; init; }

    public string PublicKeyBase64Url
    {
        get
        {
            return Base64Url.EncodeToString(PublicKey);
        }
    }

    public static VapidKey Generate(DateTimeOffset now)
    {
        using var key = ECDsa.Create(ECCurve.NamedCurves.nistP256);
        var parameters = key.ExportParameters(includePrivateParameters: true);
        return new() { Id = SingletonId, PublicKey = [0x04, .. parameters.Q.X!, .. parameters.Q.Y!], PrivateKey = parameters.D!, CreatedAt = now };
    }

    /// <summary>The <c>Authorization</c> header value for the push service of <paramref name="endpoint"/>.</summary>
    public string CreateAuthorization(Uri endpoint, string subject, DateTimeOffset expiresAt)
    {
        var header = Base64Url.EncodeToString("{\"typ\":\"JWT\",\"alg\":\"ES256\"}"u8);
        var claims = JsonSerializer.SerializeToUtf8Bytes(new Dictionary<string, object>
        {
            ["aud"] = endpoint.GetLeftPart(UriPartial.Authority),
            ["exp"] = expiresAt.ToUnixTimeSeconds(),
            ["sub"] = subject,
        });
        var unsigned = header + "." + Base64Url.EncodeToString(claims);
        using var key = ECDsa.Create(ToParameters());
        // ES256 in a JWT is the raw r || s signature (IEEE P1363), the .NET default.
        var signature = key.SignData(Encoding.ASCII.GetBytes(unsigned), HashAlgorithmName.SHA256);
        return $"vapid t={unsigned}.{Base64Url.EncodeToString(signature)}, k={PublicKeyBase64Url}";
    }

    public ECParameters ToParameters()
    {
        return new ECParameters
        {
            Curve = ECCurve.NamedCurves.nistP256,
            D = PrivateKey,
            Q = new ECPoint { X = PublicKey[1..(1 + CoordinateLength)], Y = PublicKey[(1 + CoordinateLength)..] },
        };
    }
}
