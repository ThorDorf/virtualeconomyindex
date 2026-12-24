using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Domain.Calculators.MarketplaceProfit;
using VirtualEconomyIndex.Domain.Fees;
using VirtualEconomyIndex.Web.Components.Formatting;
using VirtualEconomyIndex.Web.Pages.Items.Item;
using VirtualEconomyIndex.Web.Pages.Support;
using VirtualEconomyIndex.Web.Pages.Tools.Discovery;
using VirtualEconomyIndex.Web.Pages.Tools.Shared;
using VirtualEconomyIndex.Web.Pages.Tools.Shared.MarketplaceFees;

namespace VirtualEconomyIndex.Web.Pages.Items.Provenance;

/// <summary>
/// What a seller keeps of the price on this page, marketplace by marketplace, the most first (task WEB-022 step 4). Each line
/// leads to the calculator with this item filled in. Only a marketplace that has the item and whose fee is confirmed is named,
/// and the Steam Community Market, which every skin can be sold on.
/// </summary>
public sealed class SellingSection(
    ToolCatalogue tools,
    IToolMarketplaceFeeProvider feeProvider,
    IDisplayFormatter formatter,
    IStringLocalizer<SellingSection> text,
    IOptions<SteamMarketFeeOptions> steamFeeOptions,
    IOptions<ItemsProvenanceOptions> options) : IPageSection<ItemPageContext>
{
    private const string ItemPlaceholder = "{item}";
    private const string PricePlaceholder = "{price}";

    /// <summary>One line compares nothing.</summary>
    private const int MinimumLines = 2;

    public int Order => 553;

    public string PartialPath => "~/Pages/Items/Provenance/_Selling.cshtml";

    public ValueTask<object?> BuildModelAsync(ItemPageContext context, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);

        // An old price says nothing about a sale today, and the fees are those of marketplaces that take dollars.
        if (context.SelectedVariant is not { LowestPrice: not null, ReferencePrice.Amount: var price } || !formatter.PricesAreConvertible)
        {
            return ValueTask.FromResult<object?>(null);
        }

        var priceCents = (long)Math.Round(price * 100m, MidpointRounding.AwayFromZero);
        var sellers = (context.Comparison?.Rows ?? []).Select(row => row.MarketplaceSlug).ToHashSet(StringComparer.Ordinal);
        var steamRates = steamFeeOptions.Value.ToRates();
        var lines = new List<SellingLine>();
        foreach (var marketplace in feeProvider.GetAll().Where(marketplace => marketplace.IsConfirmed))
        {
            var isSteam = marketplace.Schedule.FeeModel == MarketplaceFeeModel.SteamExact;
            if ((isSteam || sellers.Contains(marketplace.Slug))
                && ToolPath(isSteam ? options.Value.SteamTool : options.Value.MarketplaceTool, context, price) is { } path
                && SellerProceedsCalculator.SellerProceedsCents(priceCents, marketplace.Schedule, steamRates) is { } proceedsCents)
            {
                lines.Add(new SellingLine(
                    marketplace.Name,
                    formatter.FormatPrice(proceedsCents / 100m),
                    proceedsCents * 100m / priceCents,
                    isSteam ? text["SteamWallet"].Value : null,
                    path));
            }
        }

        return ValueTask.FromResult<object?>(lines.Count < MinimumLines
            ? null
            : new SellingModel(
                text["Heading", formatter.FormatPrice(price)].Value,
                [.. lines.OrderByDescending(line => line.KeptPercent).ThenBy(line => line.MarketplaceName, StringComparer.Ordinal)]));
    }

    /// <summary>The address of the calculator with this item filled in, or null when the game has no such tool.</summary>
    private string? ToolPath(ItemToolLinkOptions tool, ItemPageContext context, decimal price) =>
        tools.Find(context.Item.Game.Slug, tool.Slug) is not { } descriptor
            ? null
            : ToolsDiscoveryPaths.ToolPagePath(descriptor) + tool.QueryFormat
                .Replace(ItemPlaceholder, Uri.EscapeDataString(context.Item.Item.Slug), StringComparison.Ordinal)
                .Replace(PricePlaceholder, formatter.FormatInvariantAmount(price), StringComparison.Ordinal);
}

/// <summary>The model of <c>_Selling.cshtml</c>.</summary>
public sealed record SellingModel(string Heading, IReadOnlyList<SellingLine> Lines);

/// <summary>One marketplace: what the seller receives, and the same as a share of the price.</summary>
public sealed record SellingLine(string MarketplaceName, string ProceedsText, decimal KeptPercent, string? Note, string Path);
