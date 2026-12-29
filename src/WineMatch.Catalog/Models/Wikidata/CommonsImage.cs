using System.Net;
using System.Text.RegularExpressions;

namespace WineMatch.Catalog.Models.Wikidata;

/// <summary>A Commons photo ready for the import: where to download it, its author, licence and page.</summary>
public sealed partial record CommonsImage(string FileName, string Url, string? Credit, string? License, string? Page)
{
    /// <summary>Null when Commons gave no copy of the file (missing, or not an image).</summary>
    public static CommonsImage? From(CommonsPage page)
    {
        var info = page.ImageInfo is { Count: > 0 } list ? list[0] : null;
        if (page.Title is null || info?.ThumbUrl is not { Length: > 0 and <= Drink.ImageUrlMaxLength } url)
        {
            return null;
        }

        var credit = Shorten(PlainText(MetadataOf(info, "Artist")), Drink.ImageCreditMaxLength);
        var license = Shorten(PlainText(MetadataOf(info, "LicenseShortName")), Drink.ImageLicenseMaxLength);
        var descriptionPage = info.DescriptionUrl is { Length: <= Drink.ImagePageMaxLength } link ? link : null;
        return new CommonsImage(FileNameOf(page.Title), url, credit, license, descriptionPage);
    }

    /// <summary>"File:Fernet_Stock.jpg" and "Fernet Stock.jpg" are the same file.</summary>
    public static string FileNameOf(string title)
    {
        var name = title.StartsWith("File:", StringComparison.Ordinal) ? title["File:".Length..] : title;
        return name.Replace('_', ' ');
    }

    private static string? MetadataOf(CommonsImageInfo info, string key)
    {
        return info.Metadata is not null && info.Metadata.TryGetValue(key, out var value) ? value.Value : null;
    }

    /// <summary>The author comes as HTML (a link to the user page): the credit shows its text.</summary>
    private static string? PlainText(string? html)
    {
        if (string.IsNullOrWhiteSpace(html))
        {
            return null;
        }

        var text = WebUtility.HtmlDecode(Tags().Replace(html, " "));
        text = string.Join(' ', text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
        return text.Length == 0 ? null : text;
    }

    private static string? Shorten(string? text, int max)
    {
        return text is null || text.Length <= max ? text : text[..max];
    }

    [GeneratedRegex("<[^>]+>")]
    private static partial Regex Tags();
}
