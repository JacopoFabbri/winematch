using WineMatch.Notifications.Models;

namespace WineMatch.Notifications.Tests;

public sealed class EmailTemplateTests
{
    public static TheoryData<string, NotificationType> All()
    {
        var data = new TheoryData<string, NotificationType>();
        foreach (var language in NotificationLimits.Languages)
        {
            foreach (var type in Enum.GetValues<NotificationType>())
            {
                data.Add(language, type);
            }
        }

        return data;
    }

    [Theory]
    [MemberData(nameof(All))]
    public void EveryLanguageAndType_FillsEveryPlaceholder(string language, NotificationType type)
    {
        var email = EmailTemplate.For(language, type).Render("anna@example.com", "Bruno", "https://site/x", "https://site/settings");

        Assert.Equal("anna@example.com", email.To);
        // Removed content names nobody.
        Assert.Equal(type != NotificationType.ContentRemoved, email.Subject.Contains("Bruno", StringComparison.Ordinal));
        Assert.Contains("https://site/x", email.Body, StringComparison.Ordinal);
        Assert.Contains("https://site/settings", email.Body, StringComparison.Ordinal);
        Assert.DoesNotContain("{", email.Subject + email.Body, StringComparison.Ordinal);
    }

    [Fact]
    public void UnknownLanguage_IsItalian_AndNoName_IsSomeone()
    {
        var email = EmailTemplate.For("pt", NotificationType.LikeReceived).Render("a@example.com", null, "l", "s");

        Assert.Equal("A Qualcuno piace la tua scheda", email.Subject);
    }
}
