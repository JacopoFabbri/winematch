using WineMatch.Catalog.Models;

namespace WineMatch.Catalog.Tests;

public sealed class SearchTextTests
{
    [Theory]
    [InlineData("Château Margaux", "chateau margaux")]
    [InlineData("  Ca' del Bosco  ", "ca del bosco")]
    [InlineData("Jägermeister", "jagermeister")]
    [InlineData("Fernet-Branca", "fernet branca")]
    [InlineData("", "")]
    public void From_IsLowercaseWithoutAccentsAndPunctuation(string input, string expected)
    {
        Assert.Equal(expected, SearchText.From(input).Value);
    }

    [Fact]
    public void From_JoinsTheParts_AndSkipsEmptyOnes()
    {
        Assert.Equal("es gianfranco fino primitivo", SearchText.From("Es", null, "Gianfranco Fino", " ", "Primitivo").Value);
    }
}
