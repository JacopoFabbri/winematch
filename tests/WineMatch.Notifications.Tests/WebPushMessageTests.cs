using System.Buffers.Text;
using System.Security.Cryptography;
using System.Text;
using WineMatch.Notifications.Models;

namespace WineMatch.Notifications.Tests;

public sealed class WebPushMessageTests
{
    /// <summary>RFC 8291, appendix A: the browser side of the example. With the same derivation as the sender, it
    /// proves that what the server encrypts is what browsers decrypt.</summary>
    [Fact]
    public void Rfc8291Example_IsReadByTheBrowser()
    {
        using var userAgent = KeyOf("q1dXpw3UpT5VOmu_cf_v6ih07Aems3njxI-JWgLcM94", "BCVxsr7N_eNgVRqvHtD0zTZsEc6-VV-JvLexhqUzORcxaOzi6-AYWXvTBHm4bjyPjs7Vd8pZGH6SRpkNtoIAiw4");
        var body = Base64Url.DecodeFromChars("DGv6ra1nlYgDCS1FRnbzlwAAEABBBP4z9KsN6nGRTbVYI_c7VJSPQTBtkgcy27mlmlMoZIIgDll6e3vCYLocInmYWAmS6TlzAC8wEqKK6PBru3jl7A_yl95bQpu6cVPTpK4Mqgkf1CXztLVBSt2Ks3oZwbuwXPXLWyouBWLVWGNWQexSgSxsj_Qulcy4a-fN");

        var plaintext = WebPushMessage.Decrypt(body, userAgent, Base64Url.DecodeFromChars("BTBZMqHH6r4Tts7J_aSIgg"));

        Assert.Equal("When I grow up, I want to be a watermelon", Encoding.UTF8.GetString(plaintext));
    }

    [Fact]
    public void FreshKeys_EveryMessageDiffers_AndRoundTrips()
    {
        using var browser = new Browser();
        var plaintext = Encoding.UTF8.GetBytes("{\"type\":\"LikeReceived\"}");

        var first = WebPushMessage.Encrypt(plaintext, WebPushMessage.PublicKeyOf(browser.Key), browser.Auth);
        var second = WebPushMessage.Encrypt(plaintext, WebPushMessage.PublicKeyOf(browser.Key), browser.Auth);

        Assert.NotEqual(first.Body, second.Body);
        Assert.Equal(plaintext, browser.Read(first.Body));
        Assert.Equal(plaintext, browser.Read(second.Body));
    }

    [Fact]
    public void WrongAuthSecret_CannotRead()
    {
        using var browser = new Browser();
        var message = WebPushMessage.Encrypt([1, 2, 3], WebPushMessage.PublicKeyOf(browser.Key), browser.Auth);

        Assert.ThrowsAny<CryptographicException>(() => WebPushMessage.Decrypt(message.Body, browser.Key, new byte[16]));
    }

    private static ECDiffieHellman KeyOf(string privateKey, string publicKey)
    {
        var q = Base64Url.DecodeFromChars(publicKey);
        return ECDiffieHellman.Create(new ECParameters
        {
            Curve = ECCurve.NamedCurves.nistP256,
            D = Base64Url.DecodeFromChars(privateKey),
            Q = new ECPoint { X = q[1..33], Y = q[33..] },
        });
    }
}
