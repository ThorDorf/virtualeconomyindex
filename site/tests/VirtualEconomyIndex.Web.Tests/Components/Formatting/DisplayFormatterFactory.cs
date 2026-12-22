using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Web.Components.Formatting;
using VirtualEconomyIndex.Web.Hosting;

namespace VirtualEconomyIndex.Web.Tests.Components.Formatting;

/// <summary>Builds a <see cref="DisplayFormatter"/> with the real resource file and the default or given thresholds and page currency.</summary>
internal static class DisplayFormatterFactory
{
    public static DisplayFormatter Create(FreshnessOptions? freshnessOptions = null, IPageCurrency? pageCurrency = null)
    {
        var provider = new ServiceCollection()
            .AddLogging()
            .AddLocalization(options => options.ResourcesPath = WebHostServiceCollectionExtensions.ResourcesPath)
            .BuildServiceProvider();
        var localizer = provider.GetRequiredService<IStringLocalizer<DisplayFormatter>>();
        return new DisplayFormatter(localizer, Options.Create(freshnessOptions ?? new FreshnessOptions()), pageCurrency);
    }
}
