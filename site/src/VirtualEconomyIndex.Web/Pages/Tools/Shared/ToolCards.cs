using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Web.Features.Images;
using VirtualEconomyIndex.Web.Pages.Support;

namespace VirtualEconomyIndex.Web.Pages.Tools.Shared;

/// <summary>The tools of a game as cards, each with the picture of the item named in <see cref="ToolsOptions.Pictures"/>, and after them those that stand on other pages.</summary>
public sealed class ToolCards(
    ToolCatalogue catalogue,
    IStringLocalizerFactory localizerFactory,
    IItemPageQuery itemPageQuery,
    IItemPictureColour pictureColour,
    IStringLocalizer<ToolShared> sharedText,
    IOptions<PlacePictureOptions> placePictures,
    IOptions<ToolsOptions> options)
{
    /// <summary>The slug of the item a tool opens with, or null when none is configured.</summary>
    public string? GetExampleItem(string gameSlug, string toolSlug) =>
        options.Value.Pictures.TryGetValue(gameSlug, out var pictures) && pictures.TryGetValue(toolSlug, out var itemSlug) ? itemSlug : null;

    public async Task<IReadOnlyList<ToolCard>> GetAsync(string gameSlug, string? exceptToolSlug, CancellationToken cancellationToken)
    {
        var cards = new List<ToolCard>();
        foreach (var tool in catalogue.GetTools(gameSlug).Where(tool => tool.ToolSlug != exceptToolSlug))
        {
            var text = localizerFactory.Create(tool.ResourceType);
            var picture = GetExampleItem(gameSlug, tool.ToolSlug) is { } itemSlug
                ? (await itemPageQuery.GetAsync(gameSlug, itemSlug, cancellationToken))?.Item.ImageSourceUrl
                : null;
            picture ??= placePictures.Value.Find(tool.ToolSlug);
            cards.Add(new ToolCard(
                $"/{gameSlug}/tools/{tool.ToolSlug}/",
                text[tool.TitleResourceKey].Value,
                text[tool.SummaryResourceKey].Value,
                picture is null ? tool.Tint : pictureColour.GetHueStep(picture),
                picture));
        }

        if (options.Value.LinkedTools.TryGetValue(gameSlug, out var linked))
        {
            cards.AddRange(linked.Select(tool => new ToolCard(
                tool.Path,
                sharedText[$"Linked:{tool.Key}:Title"].Value,
                sharedText[$"Linked:{tool.Key}:Summary"].Value,
                tool.Tint,
                tool.ImageKey)));
        }

        return cards;
    }
}
