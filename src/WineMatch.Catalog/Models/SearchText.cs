using System.Globalization;
using System.Text;

namespace WineMatch.Catalog.Models;

/// <summary>
/// Lowercase text without accents and punctuation, used both for the stored search column and for the query, so
/// "Nonino" finds "nonino" and "Château" finds "chateau" with the same trigram index.
/// </summary>
public sealed record SearchText(string Value)
{
    public static SearchText From(params string?[] parts)
    {
        var text = new StringBuilder();
        foreach (var part in parts)
        {
            if (string.IsNullOrWhiteSpace(part))
            {
                continue;
            }

            if (text.Length > 0)
            {
                text.Append(' ');
            }

            AppendNormalized(text, part);
        }

        return new SearchText(CollapseSpaces(text.ToString()));
    }

    private static void AppendNormalized(StringBuilder text, string part)
    {
        foreach (var c in part.Normalize(NormalizationForm.FormD))
        {
            if (CharUnicodeInfo.GetUnicodeCategory(c) == UnicodeCategory.NonSpacingMark)
            {
                continue;
            }

            text.Append(char.IsLetterOrDigit(c) ? char.ToLowerInvariant(c) : ' ');
        }
    }

    private static string CollapseSpaces(string text)
    {
        return string.Join(' ', text.Split(' ', StringSplitOptions.RemoveEmptyEntries));
    }
}
