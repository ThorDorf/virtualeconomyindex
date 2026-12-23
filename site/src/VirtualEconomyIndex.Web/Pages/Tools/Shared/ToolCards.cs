using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Web.Features.Images;

namespace VirtualEconomyIndex.Web.Pages.Tools.Shared;

/// <summary>The tools of a game as cards, each with the picture of the item named in <see cref="ToolsOptions.Pictures"/>.</summary>
public sealed class ToolCards(
    ToolCatalogue catalogue,
    IStringLocalizerFactory localizerFactory,
    IItemPageQuery itemPageQuery,
    IItemPictureColour pictureColour,
    IOptions<ToolsOptions> options)
{
    /// <summary>The slug of the item a tool opens with, or null when none is configured.</summary>
    public string? GetExampleItem(string toolSlug) => options.Value.Pictures.TryGetValue(toolSlug, out var itemSlug) ? itemSlug : null;

    public async Task<IReadOnlyList<ToolCard>> GetAsync(string gameSlug, string? exceptToolSlug, CancellationToken cancellationToken)
    {
        var cards = new List<ToolCard>();
        foreach (var tool in catalogue.GetTools(gameSlug).Where(tool => tool.ToolSlug != exceptToolSlug))
        {
            var text = localizerFactory.Create(tool.ResourceType);
            var picture = GetExampleItem(tool.ToolSlug) is { } itemSlug
                ? (await itemPageQuery.GetAsync(gameSlug, itemSlug, cancellationToken))?.Item.ImageSourceUrl
                : null;
            cards.Add(new ToolCard(
                $"/{gameSlug}/tools/{tool.ToolSlug}/",
                text[tool.TitleResourceKey].Value,
                text[tool.SummaryResourceKey].Value,
                picture is null ? tool.Tint : pictureColour.GetHueStep(picture),
                picture ?? tool.ImageKey));
        }

        return cards;
    }
}
