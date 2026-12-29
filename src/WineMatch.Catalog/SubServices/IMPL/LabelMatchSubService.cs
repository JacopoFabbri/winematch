using WineMatch.Catalog.Models;
using WineMatch.Catalog.Repositories.INT;
using WineMatch.Catalog.SubServices.INT;
using WineMatch.ServiceDefaults.Models;

namespace WineMatch.Catalog.SubServices.IMPL;

public sealed class LabelMatchSubService : ILabelMatchSubService
{
    /// <summary>
    /// Below this score the drink is not proposed: the whole producer alone (30) is enough, so a label where only
    /// the producer was read proposes its drinks; a third of the name alone is not.
    /// </summary>
    public const int MinScore = 30;

    /// <summary>
    /// Share of the score given by the name: labels print the name big and the producer small, so the OCR often reads
    /// only the name. A drink without producer is scored on the name alone.
    /// </summary>
    private const double NameWeight = 0.7;

    private const int CandidatesPerWord = 15;
    private const int MaxScore = 100;

    /// <summary>OCR mistakes one letter now and then: long words may differ by one edit.</summary>
    private const int FuzzyMinLength = 5;

    private readonly IDrinkRepository _drinks;

    public LabelMatchSubService(IDrinkRepository drinks)
    {
        _drinks = drinks;
    }

    public async Task<IReadOnlyList<DrinkView>> FindCandidatesAsync(LabelText label, DrinkCategory? category, CancellationToken ct)
    {
        var page = PageRequest.Create(1, CandidatesPerWord);
        var found = new Dictionary<Guid, DrinkView>();
        foreach (var word in label.SearchWords)
        {
            var result = await _drinks.SearchApprovedAsync(word, category, page, ct);
            foreach (var drink in result.Items)
            {
                found.TryAdd(drink.Id, drink);
            }
        }

        return [.. found.Values];
    }

    public IReadOnlyList<LabelMatch> Rank(LabelText label, IReadOnlyList<DrinkView> candidates, int limit)
    {
        var matches = new List<LabelMatch>();
        foreach (var drink in candidates)
        {
            var score = ScoreOf(label, drink);
            if (score >= MinScore)
            {
                matches.Add(new LabelMatch(drink, score));
            }
        }

        return matches.OrderByDescending(ScoreOf).ThenBy(NameOf, StringComparer.Ordinal).ThenBy(IdOf).Take(limit).ToList();
    }

    /// <summary>
    /// 0-100: the share of the letters of the name's words that the label contains (weight 0.7) plus the same share
    /// for the producer (0.3).
    /// </summary>
    internal static int ScoreOf(LabelText label, DrinkView drink)
    {
        var name = CoverageOf(label, drink.Name);
        var producer = CoverageOf(label, drink.Producer);
        var share = producer is null ? name ?? 0 : (NameWeight * (name ?? 0)) + ((1 - NameWeight) * producer.Value);
        return (int)Math.Round(share * MaxScore, MidpointRounding.AwayFromZero);
    }

    /// <summary>The letters of the words of <paramref name="text"/> found on the label, out of all of them; null without words.</summary>
    private static double? CoverageOf(LabelText label, string? text)
    {
        var total = 0;
        var found = 0;
        foreach (var word in SearchText.From(text).Value.Split(' ', StringSplitOptions.RemoveEmptyEntries))
        {
            total += word.Length;
            if (Contains(label.Words, word))
            {
                found += word.Length;
            }
        }

        return total == 0 ? null : (double)found / total;
    }

    private static bool Contains(IReadOnlySet<string> words, string word)
    {
        if (words.Contains(word))
        {
            return true;
        }

        if (word.Length < FuzzyMinLength)
        {
            return false;
        }

        foreach (var candidate in words)
        {
            if (Math.Abs(candidate.Length - word.Length) <= 1 && IsOneEditAway(candidate, word))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>One substitution, insertion or deletion at most (bounded Levenshtein).</summary>
    internal static bool IsOneEditAway(string a, string b)
    {
        if (a.Length > b.Length)
        {
            (a, b) = (b, a);
        }

        var i = 0;
        var j = 0;
        var edits = 0;
        while (i < a.Length && j < b.Length)
        {
            if (a[i] == b[j])
            {
                i++;
                j++;
                continue;
            }

            if (++edits > 1)
            {
                return false;
            }

            if (a.Length == b.Length)
            {
                i++;
            }

            j++;
        }

        return edits + (b.Length - j) + (a.Length - i) <= 1;
    }

    private static int ScoreOf(LabelMatch match)
    {
        return match.Score;
    }

    private static string NameOf(LabelMatch match)
    {
        return match.Drink.Name;
    }

    private static Guid IdOf(LabelMatch match)
    {
        return match.Drink.Id;
    }
}
