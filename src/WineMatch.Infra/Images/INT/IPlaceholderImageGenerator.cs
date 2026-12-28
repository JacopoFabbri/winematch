namespace WineMatch.Infra.Images.INT;

/// <summary>Abstract illustrations (never people) for demo and test accounts.</summary>
public interface IPlaceholderImageGenerator
{
    /// <summary>A PNG: a soft gradient with a few round shapes, colors chosen by <paramref name="hue"/> (0-359).</summary>
    byte[] CreatePng(int width, int height, int hue);
}
