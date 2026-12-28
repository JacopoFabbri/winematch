using System.Security.Cryptography;
using WineMatch.Notifications.Models;

namespace WineMatch.Notifications.Tests;

/// <summary>A browser's push subscription keys, to subscribe and to read what the server sent.</summary>
internal sealed class Browser : IDisposable
{
    public ECDiffieHellman Key { get; } = ECDiffieHellman.Create(ECCurve.NamedCurves.nistP256);

    public byte[] Auth { get; } = RandomNumberGenerator.GetBytes(WebPushMessage.AuthSecretLength);

    public string Endpoint { get; } = "https://push.example.com/send/" + Guid.NewGuid().ToString("N");

    public SubscribeRequest Subscription
    {
        get
        {
            return new SubscribeRequest(Endpoint, WebPushMessage.PublicKeyOf(Key), Auth);
        }
    }

    public byte[] Read(byte[] body)
    {
        return WebPushMessage.Decrypt(body, Key, Auth);
    }

    public void Dispose()
    {
        Key.Dispose();
    }
}
