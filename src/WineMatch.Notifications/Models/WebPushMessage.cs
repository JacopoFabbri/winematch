using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text;

namespace WineMatch.Notifications.Models;

/// <summary>
/// A push message body encrypted for one browser with the <c>aes128gcm</c> content coding (RFC 8188) as Web Push
/// requires (RFC 8291): only that browser can read it, not the push service in between.
/// </summary>
public sealed record WebPushMessage(byte[] Body)
{
    public const int PublicKeyLength = 65;
    public const int AuthSecretLength = 16;
    private const int SaltLength = 16;
    private const int RecordSize = 4096;
    private const int KeyLength = 16;
    private const int NonceLength = 12;
    private const int TagLength = 16;
    private const int SecretLength = 32;
    private const byte LastRecordDelimiter = 0x02;

    private static readonly byte[] KeyInfoPrefix = Encoding.ASCII.GetBytes("WebPush: info\0");
    private static readonly byte[] ContentKeyInfo = Encoding.ASCII.GetBytes("Content-Encoding: aes128gcm\0");
    private static readonly byte[] NonceInfo = Encoding.ASCII.GetBytes("Content-Encoding: nonce\0");

    /// <summary>
    /// Encrypts <paramref name="plaintext"/> for the browser key <paramref name="userAgentPublicKey"/> and secret
    /// <paramref name="authSecret"/>. The sender key and salt are fresh for every message; the tests pass them.
    /// </summary>
    public static WebPushMessage Encrypt(byte[] plaintext, byte[] userAgentPublicKey, byte[] authSecret, ECDiffieHellman? senderKey = null, byte[]? salt = null)
    {
        using var ownedKey = senderKey is null ? ECDiffieHellman.Create(ECCurve.NamedCurves.nistP256) : null;
        var sender = senderKey ?? ownedKey!;
        salt ??= RandomNumberGenerator.GetBytes(SaltLength);
        var senderPublic = PublicKeyOf(sender);
        var (key, nonce) = DeriveKeyAndNonce(sender, userAgentPublicKey, senderPublic, userAgentPublicKey, authSecret, salt);

        var record = new byte[plaintext.Length + 1];
        plaintext.CopyTo(record, 0);
        record[^1] = LastRecordDelimiter;
        var ciphertext = new byte[record.Length];
        var tag = new byte[TagLength];
        using (var aes = new AesGcm(key, TagLength))
        {
            aes.Encrypt(nonce, record, ciphertext, tag);
        }

        var body = new byte[SaltLength + 4 + 1 + senderPublic.Length + ciphertext.Length + TagLength];
        var offset = 0;
        salt.CopyTo(body, offset);
        offset += SaltLength;
        BinaryPrimitives.WriteUInt32BigEndian(body.AsSpan(offset, 4), RecordSize);
        offset += 4;
        body[offset++] = (byte)senderPublic.Length;
        senderPublic.CopyTo(body, offset);
        offset += senderPublic.Length;
        ciphertext.CopyTo(body, offset);
        offset += ciphertext.Length;
        tag.CopyTo(body, offset);
        return new WebPushMessage(body);
    }

    /// <summary>The browser side (tests): decrypts a body with the browser's key pair and secret.</summary>
    internal static byte[] Decrypt(byte[] body, ECDiffieHellman userAgentKey, byte[] authSecret)
    {
        var salt = body[..SaltLength];
        var idLength = body[SaltLength + 4];
        var senderPublic = body[(SaltLength + 5)..(SaltLength + 5 + idLength)];
        var payload = body[(SaltLength + 5 + idLength)..];
        var userAgentPublic = PublicKeyOf(userAgentKey);
        var (key, nonce) = DeriveKeyAndNonce(userAgentKey, senderPublic, senderPublic, userAgentPublic, authSecret, salt);
        var record = new byte[payload.Length - TagLength];
        using (var aes = new AesGcm(key, TagLength))
        {
            aes.Decrypt(nonce, payload[..^TagLength], payload[^TagLength..], record);
        }

        var end = Array.LastIndexOf(record, LastRecordDelimiter);
        return record[..end];
    }

    public static byte[] PublicKeyOf(ECDiffieHellman key)
    {
        var point = key.ExportParameters(false).Q;
        return [0x04, .. point.X!, .. point.Y!];
    }

    private static (byte[] Key, byte[] Nonce) DeriveKeyAndNonce(
        ECDiffieHellman ownKey,
        byte[] otherPublic,
        byte[] senderPublic,
        byte[] userAgentPublic,
        byte[] authSecret,
        byte[] salt)
    {
        using var other = ECDiffieHellman.Create(new ECParameters
        {
            Curve = ECCurve.NamedCurves.nistP256,
            Q = new ECPoint { X = otherPublic[1..33], Y = otherPublic[33..65] },
        });
        var shared = ownKey.DeriveRawSecretAgreement(other.PublicKey);
        byte[] keyInfo = [.. KeyInfoPrefix, .. userAgentPublic, .. senderPublic];
        var inputKey = HKDF.DeriveKey(HashAlgorithmName.SHA256, shared, SecretLength, authSecret, keyInfo);
        var contentKey = HKDF.DeriveKey(HashAlgorithmName.SHA256, inputKey, KeyLength, salt, ContentKeyInfo);
        var nonce = HKDF.DeriveKey(HashAlgorithmName.SHA256, inputKey, NonceLength, salt, NonceInfo);
        return (contentKey, nonce);
    }
}
