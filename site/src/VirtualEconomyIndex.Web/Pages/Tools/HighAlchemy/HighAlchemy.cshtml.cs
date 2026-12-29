using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.OutputCaching;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Queries.Pricing;
using VirtualEconomyIndex.Web.Components.ChoiceControl;
using VirtualEconomyIndex.Web.Components.DataTable;
using VirtualEconomyIndex.Web.Components.Formatting;
using VirtualEconomyIndex.Web.Features.Content.TableShortCodes;
using VirtualEconomyIndex.Web.Pages.Tools.Shared;
using VirtualEconomyIndex.Web.Seo;

namespace VirtualEconomyIndex.Web.Pages.Tools.HighAlchemy;

/// <summary>
/// <c>/{gameSlug}/tools/high-alchemy/</c>: every item that High Level Alchemy pays more for than other players do, in a table that
/// can be sorted. The best one of the moment opens the page; a visitor can choose another one and the number of casts.
/// </summary>
[OutputCache(PolicyName = OutputCachePolicyNames.Tool)]
public sealed class HighAlchemyModel(ToolPageContext context, HighAlchemyRanking ranking, IDisplayFormatter formatter, IOptions<ToolsOptions> options) : ToolPageModel(context)
{
    public const string Slug = "high-alchemy";
    public const string PlayersParameter = "players";
    public const string FreeToPlayValue = "free";

    public const string NameColumn = "item";
    public const string ProfitColumn = "profit";
    public const string BuyLimitProfitColumn = "buy-limit-profit";
    public const string PriceColumn = "price";
    public const string AlchemyValueColumn = "alchemy-value";
    public const string BuyLimitColumn = "buy-limit";
    public const string DailyVolumeColumn = "traded";

    /// <summary>The query string name of the number of casts.</summary>
    public const string CastsField = "casts";

    private const string NoFollow = "nofollow";

    public override string ToolSlug => Slug;

    /// <summary>The prices, the rules and the best items; null without prices.</summary>
    public HighAlchemyRankingResult? Ranking { get; private set; }

    /// <summary>The item on the page: the one that was asked for, otherwise the best one of the chosen players.</summary>
    public HighAlchemyRankingEntry? Best { get; private set; }

    /// <summary>How many casts the answer counts: all that the buy limit allows, unless a visitor asks for fewer.</summary>
    public int Casts { get; private set; }

    /// <summary>The items that earn most, to choose from.</summary>
    public ToolStrip? Strip { get; private set; }

    public IReadOnlyList<HighAlchemyRow> Rows { get; private set; } = [];

    public SortState Sort { get; private set; } = new(BuyLimitProfitColumn, SortDirection.Descending);

    /// <summary>All items, or those a player without membership can use.</summary>
    public IReadOnlyList<ChoiceItem> Players { get; private set; } = [];

    public bool ShowAllColumns { get; private set; }

    public async Task<IActionResult> OnGetAsync(CancellationToken cancellationToken)
    {
        if (await PrepareToolPageAsync(cancellationToken) is { } notFound)
        {
            return notFound;
        }

        var isFreeToPlay = Request.Query[PlayersParameter] == FreeToPlayValue;
        ShowAllColumns = Request.Query[DataTableUrlBuilder.ColumnsParameter] == DataTableUrlBuilder.AllColumnsValue;
        var path = Metadata.CanonicalPath!;
        Players =
        [
            new ChoiceItem(Localise("AllItems"), path, !isFreeToPlay),
            new ChoiceItem(Localise("FreeToPlay"), $"{path}?{PlayersParameter}={FreeToPlayValue}", isFreeToPlay, NoFollow),
        ];

        Ranking = await ranking.GetAsync(GameSlug, cancellationToken);
        DescribePage(Ranking?.Alchemy.CalculatedAtUtc);
        if (Ranking is null)
        {
            return Page();
        }

        // Without a picture an item says nothing on the shelf; the table has every one.
        var offered = Ranking.Entries
            .Where(entry => entry.Item is { ImageSourceUrl: not null, ItemPagePath: not null } && (!isFreeToPlay || !entry.Item.IsMembersOnly))
            .Take(options.Value.OfferedItems)
            .ToList();
        var asked = Request.Query[ToolItemPicker.ItemField].ToString();
        Best = Ranking.Entries.FirstOrDefault(entry => asked.Length > 0 && SlugOf(entry.Item) == asked)
            ?? offered.FirstOrDefault()
            ?? Ranking.Entries.FirstOrDefault(entry => !isFreeToPlay || !entry.Item.IsMembersOnly);
        if (Best is { } best)
        {
            Casts = ToolInputReader.TryReadInteger(Request.Query[CastsField], 1, best.Casts, best.Casts, out var casts) ? casts : best.Casts;
            Strip = new ToolStrip(
                Localise("StripLabel"),
                [.. offered.Select(entry => new ToolStripItem(
                    SlugOf(entry.Item)!,
                    entry.Item.Name,
                    ToolItemPicker.Address([new(ToolItemPicker.ItemField, SlugOf(entry.Item)!), .. isFreeToPlay ? [new KeyValuePair<string, string>(PlayersParameter, FreeToPlayValue)] : Array.Empty<KeyValuePair<string, string>>()]),
                    entry.Item.ImageSourceUrl,
                    "+" + formatter.FormatCompactPrice(entry.Item.ProfitPerCast * entry.Casts),
                    entry == best))],
                [],
                null,
                Slug);
        }

        var earned = Ranking.Entries.ToDictionary(entry => entry.Item, entry => entry.Item.ProfitPerCast * entry.Casts);
        Sort = ReadSort();
        Rows = Order(
            Ranking.Alchemy.Items
                .Where(item => (!isFreeToPlay || !item.IsMembersOnly) && Ranking.Rules.IsBelievable(item))
                .Select(item => new HighAlchemyRow(item, earned.TryGetValue(item, out var profit) ? profit : null)),
            Sort);
        return Page();
    }

    /// <summary>The last part of the address of an item; null for an item without a page.</summary>
    public static string? SlugOf(HighAlchemyItemReadModel item)
    {
        ArgumentNullException.ThrowIfNull(item);
        return item.ItemPagePath?.TrimEnd('/').Split('/')[^1];
    }

    /// <summary>An item without the value stands at the end in both directions; equal ones by the profit of a cast.</summary>
    internal static IReadOnlyList<HighAlchemyRow> Order(IEnumerable<HighAlchemyRow> rows, SortState sort)
    {
        if (sort.Key == NameColumn)
        {
            return [.. sort.Direction == SortDirection.Ascending
                ? rows.OrderBy(row => row.Item.Name, StringComparer.OrdinalIgnoreCase)
                : rows.OrderByDescending(row => row.Item.Name, StringComparer.OrdinalIgnoreCase)];
        }

        var known = rows.OrderBy(row => ValueOf(row, sort.Key) is null);
        return [.. (sort.Direction == SortDirection.Ascending
                ? known.ThenBy(row => ValueOf(row, sort.Key))
                : known.ThenByDescending(row => ValueOf(row, sort.Key)))
            .ThenByDescending(row => row.Item.ProfitPerCast)];
    }

    private static decimal? ValueOf(HighAlchemyRow row, string column) => column switch
    {
        ProfitColumn => row.Item.ProfitPerCast,
        PriceColumn => row.Item.Price,
        AlchemyValueColumn => row.Item.AlchemyValue,
        BuyLimitColumn => row.Item.BuyLimit,
        DailyVolumeColumn => row.Item.DailyVolume,
        _ => row.ProfitPerBuyLimit,
    };

    /// <summary>An unknown column or direction gives the order the page opens with.</summary>
    private SortState ReadSort()
    {
        var column = Request.Query[DataTableUrlBuilder.SortParameter].ToString();
        return column is NameColumn or ProfitColumn or BuyLimitProfitColumn or PriceColumn or AlchemyValueColumn or BuyLimitColumn or DailyVolumeColumn
            ? new SortState(column, Request.Query[DataTableUrlBuilder.DirectionParameter] == DataTableUrlBuilder.AscendingValue ? SortDirection.Ascending : SortDirection.Descending)
            : Sort;
    }
}
