using Microsoft.Extensions.DependencyInjection;
using WineMatch.Infra.Images.IMPL;
using WineMatch.Infra.Images.INT;

namespace WineMatch.Infra.Images;

public static class ImageServiceCollectionExtensions
{
    /// <summary>Registers <see cref="IImageProcessor"/> and the placeholder generator (stateless, so singletons).</summary>
    public static IServiceCollection AddImageProcessing(this IServiceCollection services)
    {
        services.AddSingleton<IImageProcessor, SkiaImageProcessor>();
        services.AddSingleton<IPlaceholderImageGenerator, SkiaPlaceholderImageGenerator>();
        return services;
    }
}
