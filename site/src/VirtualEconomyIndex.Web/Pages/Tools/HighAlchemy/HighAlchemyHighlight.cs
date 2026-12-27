using Microsoft.Extensions.Localization;
using VirtualEconomyIndex.Web.Components.Formatting;
using VirtualEconomyIndex.Web.Features.Content.TableShortCodes;
using VirtualEconomyIndex.Web.Pages.Tools.Shared;
using VirtualEconomyIndex.Web.Seo.Routing;

namespace VirtualEconomyIndex.Web.Pages.Tools.HighAlchemy;

/// <summary>The best item of the moment and what each cast on it earns.</summary>
internal sealed class HighAlchemyHighlight(
    HighAlchemyRanking ranking,
    IDisplayFormatter formatter,
    IGameSlugCache gameSlugCache,
    IStringLocalizer<HighAlchemyModel> text) : IToolHighlight
{
    public string ToolSlug => HighAlchemyModel.Slug;

    public async Task<ToolHighlight?> GetAsync(string gameSlug, CancellationToken cancellationToken) =>
        await ranking.GetAsync(gameSlug, cancellationToken) is { Entries: [var best, ..] }
            ? new ToolHighlight(best.Item.Name, text["Earns", formatter.FormatPrice(best.Item.ProfitPerCast, gameSlugCache.GetCurrencyCode(gameSlug))].Value)
            : null;
}
