using System.Globalization;
using System.Text.RegularExpressions;
using WineMatch.Catalog.Models;
using WineMatch.Catalog.SubServices.INT;
using WineMatch.ServiceDefaults.Errors;

namespace WineMatch.Catalog.SubServices.IMPL;

public sealed partial class LabelTextSubService : ILabelTextSubService
{
    public const int MaxTextLength = 4000;

    private const int MinWordLength = 3;
    private const int MaxSearchWords = 6;
    private const int FirstVintage = 1950;
    private const decimal MaxAbv = 80m;

    /// <summary>
    /// Words printed on most labels that say nothing about which drink it is (types, legal mentions, units), in the
    /// five languages of the site. Searching with them would bring up half the catalog.
    /// </summary>
    private static readonly HashSet<string> Noise =
    [
        "vino", "vin", "wine", "wein", "rosso", "bianco", "rose", "red", "white", "rouge", "blanc", "tinto", "blanco",
        "denominazione", "origine", "controllata", "garantita", "doc", "docg", "igt", "igp", "aoc", "aop", "dop",
        "appellation", "controlee", "protegee", "indicazione", "geografica", "tipica", "protetta",
        "imbottigliato", "prodotto", "prodotta", "italia", "italy", "france", "product", "produce", "produced",
        "bottled", "contiene", "contains", "solfiti", "sulfites", "sulphites", "contient", "enthalt", "sulfitos",
        "vol", "alc", "alcohol", "alcool", "alkohol", "cl", "ml", "litre", "liter", "litri", "the", "and", "per", "del",
        "della", "dei", "di", "da", "les", "des", "von", "und", "der", "die", "das", "con", "with", "avec", "mit",
        "birra", "beer", "biere", "bier", "cerveza", "amaro", "liquore", "liqueur", "likor", "licor", "since", "dal",
        "estate", "tenuta", "cantina", "cantine", "winery", "domaine", "chateau", "weingut", "bodega", "bodegas",
        "anno", "year", "annee", "jahrgang", "cosecha", "vendemmia", "harvest", "millesime", "riserva", "reserve",
    ];

    public LabelText Parse(string? text, DateTimeOffset now)
    {
        var raw = text?.Trim() ?? string.Empty;
        if (raw.Length == 0 || raw.Length > MaxTextLength)
        {
            var code = raw.Length == 0 ? FieldErrorCodes.Required : FieldErrorCodes.TooLong;
            throw new WineMatchException(
                ErrorCodes.ValidationFailed,
                "The label text is empty or too long.",
                extensions: new Dictionary<string, object?> { [ProblemDetailsExtensionKeys.Problems] = new[] { FieldProblem.Create("text", code) } });
        }

        var words = new HashSet<string>(StringComparer.Ordinal);
        foreach (var word in SearchText.From(raw).Value.Split(' ', StringSplitOptions.RemoveEmptyEntries))
        {
            words.Add(word);
        }

        return new LabelText(words, SearchWordsOf(words), VintageOf(raw, now.Year), AbvOf(raw));
    }

    /// <summary>The longest words that are not noise nor numbers: long words are the distinctive ones (names).</summary>
    private static List<string> SearchWordsOf(HashSet<string> words)
    {
        var candidates = new List<string>();
        foreach (var word in words)
        {
            if (word.Length < MinWordLength || Noise.Contains(word) || IsNumber(word))
            {
                continue;
            }

            candidates.Add(word);
        }

        return candidates.OrderByDescending(LengthOf).ThenBy(Self, StringComparer.Ordinal).Take(MaxSearchWords).ToList();
    }

    /// <summary>The first year from 1950 to this year: later years are lot numbers or phone numbers.</summary>
    private static int? VintageOf(string raw, int thisYear)
    {
        foreach (Match match in Year().Matches(raw))
        {
            var year = int.Parse(match.Value, CultureInfo.InvariantCulture);
            if (year >= FirstVintage && year <= thisYear)
            {
                return year;
            }
        }

        return null;
    }

    /// <summary>"13,5% vol", "13.5 % alc.", "ALC. 40%": the first percentage up to 80.</summary>
    private static decimal? AbvOf(string raw)
    {
        foreach (Match match in Percent().Matches(raw))
        {
            var number = match.Groups["value"].Value.Replace(',', '.');
            if (decimal.TryParse(number, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var abv) && abv > 0 && abv <= MaxAbv)
            {
                return abv;
            }
        }

        return null;
    }

    private static bool IsNumber(string word)
    {
        foreach (var c in word)
        {
            if (!char.IsDigit(c))
            {
                return false;
            }
        }

        return true;
    }

    private static int LengthOf(string word)
    {
        return word.Length;
    }

    private static string Self(string word)
    {
        return word;
    }

    [GeneratedRegex(@"(?<!\d)(19|20)\d\d(?!\d)", RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 1000)]
    private static partial Regex Year();

    [GeneratedRegex(@"(?<value>\d{1,2}(?:[.,]\d{1,2})?)\s*%", RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 1000)]
    private static partial Regex Percent();
}
