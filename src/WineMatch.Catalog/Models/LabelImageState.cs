namespace WineMatch.Catalog.Models;

/// <summary>
/// The photo of the label. The gateway owns the files: it downloads <see cref="Pending"/> ones from their source,
/// stores them and reports the stored id back.
/// </summary>
public enum LabelImageState
{
    None,
    Pending,
    Stored,

    /// <summary>The download failed <see cref="Drink.MaxImageAttempts"/> times: the drink stays without photo.</summary>
    Failed,
}
