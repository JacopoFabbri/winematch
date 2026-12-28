namespace WineMatch.Infra.Images.INT;

/// <summary>Turns an uploaded JPEG, PNG or WebP into reduced WebP variants, with the EXIF orientation applied.</summary>
public interface IImageProcessor
{
    /// <summary>Throws <see cref="ImageInvalidException"/> for anything that is not an accepted image.</summary>
    IReadOnlyList<ProcessedImage> Process(byte[] content, ImageProcessRequest request);
}
