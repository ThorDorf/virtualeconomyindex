using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Web.Components.Formatting;
using VirtualEconomyIndex.Web.Pages.Items.Item;
using VirtualEconomyIndex.Web.Pages.Support;
using VirtualEconomyIndex.Web.Pages.Tools.Discovery;
using VirtualEconomyIndex.Web.Pages.Tools.Shared;

namespace VirtualEconomyIndex.Web.Pages.Items.Provenance;

/// <summary>"Tools for this item" (task WEB-022 step 4): the registered tools, filled in with this item.</summary>
public sealed class ItemToolsSection(
    ToolCatalogue tools,
    IStringLocalizerFactory localizerFactory,
    IDisplayFormatter formatter,
    IOptions<ItemsProvenanceOptions> options) : IPageSection<ItemPageContext>
{
    private const string ItemPlaceholder = "{item}";
    private const string PricePlaceholder = "{price}";

    public int Order => 1100;

    public string PartialPath => "~/Pages/Items/Provenance/_ItemTools.cshtml";

    public ValueTask<object?> BuildModelAsync(ItemPageContext context, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);

        var links = new List<ItemToolLink>();
        foreach (var tool in options.Value.Tools)
        {
            if (tools.Find(context.Item.Game.Slug, tool.Slug) is not { } descriptor)
            {
                continue;
            }

            var localizer = localizerFactory.Create(descriptor.ResourceType);
            links.Add(new ItemToolLink(
                localizer[descriptor.TitleResourceKey].Value,
                localizer[descriptor.SummaryResourceKey].Value,
                ToolsDiscoveryPaths.ToolPagePath(descriptor) + BuildQuery(tool.QueryFormat, context)));
        }

        return ValueTask.FromResult<object?>(links.Count == 0 ? null : new ItemToolsModel(links));
    }

    private string BuildQuery(string format, ItemPageContext context)
    {
        var price = context.SelectedVariant?.ReferencePrice?.Amount;
        if (price is null && format.Contains(PricePlaceholder, StringComparison.Ordinal))
        {
            return string.Empty;
        }

        return format
            .Replace(ItemPlaceholder, Uri.EscapeDataString(context.Item.Item.Slug), StringComparison.Ordinal)
            .Replace(PricePlaceholder, price is { } amount ? formatter.FormatInvariantAmount(amount) : string.Empty, StringComparison.Ordinal);
    }
}

/// <summary>The model of <c>_ItemTools.cshtml</c>.</summary>
public sealed record ItemToolsModel(IReadOnlyList<ItemToolLink> Links);

public sealed record ItemToolLink(string Title, string Summary, string Url);
