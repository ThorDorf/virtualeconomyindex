using Microsoft.Extensions.DependencyInjection;
using VirtualEconomyIndex.Web.Hosting;
using VirtualEconomyIndex.Web.Seo.Patterns;

namespace VirtualEconomyIndex.Web.Tests.Seo.Patterns;

/// <summary>Builds the pattern builders with the real resource files.</summary>
internal static class PatternBuilderFactory
{
    private static ServiceProvider CreateProvider() => new ServiceCollection()
        .AddLogging()
        .AddLocalization(options => options.ResourcesPath = WebHostServiceCollectionExtensions.ResourcesPath)
        .AddSingleton<IPagePatternBuilder, PagePatternBuilder>()
        .AddSingleton<IImageAlternativeTextBuilder, ImageAlternativeTextBuilder>()
        .BuildServiceProvider();

    public static IPagePatternBuilder CreatePage() => CreateProvider().GetRequiredService<IPagePatternBuilder>();

    public static IImageAlternativeTextBuilder CreateImage() => CreateProvider().GetRequiredService<IImageAlternativeTextBuilder>();
}
