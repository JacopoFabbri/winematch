namespace WineMatch.Infra.Images;

public enum ImageFitMode
{
    /// <summary>The whole image, its longer side at most the size (never enlarged).</summary>
    Fit,

    /// <summary>The centered square, its side the size (never enlarged).</summary>
    Square,
}
