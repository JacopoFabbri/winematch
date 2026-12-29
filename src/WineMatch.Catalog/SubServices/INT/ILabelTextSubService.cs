using WineMatch.Catalog.Models;

namespace WineMatch.Catalog.SubServices.INT;

/// <summary>Reads the text of a label: words, vintage, alcohol. Pure logic.</summary>
public interface ILabelTextSubService
{
    /// <summary>Throws VALIDATION_FAILED (<c>text</c>: Required, TooLong) when there is nothing usable.</summary>
    LabelText Parse(string? text, DateTimeOffset now);
}
