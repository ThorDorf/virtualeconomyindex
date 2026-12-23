using System.Globalization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.OutputCaching;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Data.Queries.Pricing;
using VirtualEconomyIndex.Domain.Calculators.Shared;
using VirtualEconomyIndex.Domain.Calculators.WhatIfPurchase;
using VirtualEconomyIndex.Domain.Indexes;
using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Web.Components.ChoiceControl;
using VirtualEconomyIndex.Web.Components.Formatting;
using VirtualEconomyIndex.Web.Pages.Tools.Shared;
using VirtualEconomyIndex.Web.Seo;

namespace VirtualEconomyIndex.Web.Pages.Tools.WhatIfPurchase;

/// <summary>
/// <c>/{gameSlug}/tools/what-if-you-had-bought/</c>: what an amount spent on an item on a past day is worth at the latest price
/// (task TLS-021). Item, day and amount are chosen by tapping; below stand examples taken from the movers snapshots. An address
/// with a question is an answer that can be shared and is never indexed.
/// </summary>
[OutputCache(PolicyName = OutputCachePolicyNames.Tool)]
public sealed class WhatIfPurchaseModel(
    ToolPageContext context,
    IItemPageQuery itemPageQuery,
    IPurchaseHistoryQuery purchaseHistoryQuery,
    IMoversQuery moversQuery,
    ToolItemPicker itemPicker,
    IDisplayFormatter formatter,
    TimeProvider timeProvider,
    IOptions<WhatIfPurchaseOptions> options,
    IStringLocalizer<WhatIfPurchaseModel> text) : ToolPageModel(context)
{
    public const string Slug = "what-if-you-had-bought";
    public const string DateField = "date";
    public const string AmountField = "amount";

    private const string DateFormat = "yyyy-MM-dd";
    private const char VariantSeparator = '.';

    /// <summary>The examples follow the movers of this window, so their purchase lies as many days back.</summary>
    private const string ExampleWindowKey = MoversWindowKeys.Days30;
    private const int ExampleDays = 30;

    public override string ToolSlug => Slug;

    public ItemPageReadModel? Item { get; private set; }

    public ItemPageVariantReadModel? Variant { get; private set; }

    /// <summary>The day of the purchase as the date field takes it, with the first and last day that can be chosen.</summary>
    public (string Value, string First, string Last) Day { get; private set; }

    /// <summary>The answer, or null when the item is unknown or has no history.</summary>
    public WhatIfPurchaseOutcome? Outcome { get; private set; }

    /// <summary>The same question for other amounts.</summary>
    public IReadOnlyList<ChoiceItem> Amounts { get; private set; } = [];

    /// <summary>The same question for other days.</summary>
    public IReadOnlyList<ChoiceItem> Periods { get; private set; } = [];

    /// <summary>The same question for every version of the item that has a price, the asked one included.</summary>
    public IReadOnlyList<ChoiceItem> Variants { get; private set; } = [];

    public ToolStrip? Strip { get; private set; }

    /// <summary>The amount of the examples, in the currency of the page.</summary>
    public decimal DefaultAmount => DefaultAmountCents / 100m;

    private long DefaultAmountCents => GameSettings.DefaultAmountCents ?? options.Value.DefaultAmountCents;

    private WhatIfPurchaseGameOptions GameSettings => options.Value.Games[GameSlug];

    /// <summary>The items whose price rose most, strongest first.</summary>
    public IReadOnlyList<WhatIfPurchaseOutcome> RisenExamples { get; private set; } = [];

    /// <summary>The items whose price fell most, strongest first.</summary>
    public IReadOnlyList<WhatIfPurchaseOutcome> FallenExamples { get; private set; } = [];

    public async Task<IActionResult> OnGetAsync(CancellationToken cancellationToken)
    {
        if (await PrepareToolPageAsync(cancellationToken) is { } notFound)
        {
            return notFound;
        }

        DescribePage();
        var today = DateOnly.FromDateTime(timeProvider.GetUtcNow().UtcDateTime);
        var firstDay = today.AddDays(-options.Value.MaximumDays);
        RisenExamples = await LoadExamplesAsync(MoversDirection.Gainers, firstDay, cancellationToken);
        FallenExamples = await LoadExamplesAsync(MoversDirection.Losers, firstDay, cancellationToken);

        var asked = Request.Query[ToolItemPicker.ItemField].ToString();
        if (Request.Query.ContainsKey(ToolItemPicker.ItemField) || Request.Query.ContainsKey(DateField) || Request.Query.ContainsKey(AmountField))
        {
            Metadata.IndexState = IndexState.NoIndex;
        }

        var amountCents = ToolInputReader.TryReadMoney(Request.Query[AmountField], MoneyAmountParser.MinimumCents, out var entered) ? entered : DefaultAmountCents;
        if (asked.Length > 0)
        {
            await AnswerAsync(asked, amountCents, firstDay, today, cancellationToken);
        }
        else
        {
            await OpenAsync(amountCents, firstDay, today, cancellationToken);
        }

        IReadOnlyList<KeyValuePair<string, string>> kept = Request.Query.ContainsKey(DateField) || Request.Query.ContainsKey(AmountField)
            ? [.. Day.Value is null ? Array.Empty<KeyValuePair<string, string>>() : [new(DateField, Day.Value)], new(AmountField, FormatAmount(amountCents))]
            : [];
        Strip = await itemPicker.GetStripAsync(WithHistory(firstDay, today) with { CurrentSlug = Item?.Item.Slug, Kept = kept }, Request.Query, cancellationToken);
        return Page();
    }

    /// <summary>Offers only items that had a price before yesterday: every other tap would end without an answer.</summary>
    private ToolItemChoice WithHistory(DateOnly firstDay, DateOnly today) => new(
        GameSlug,
        null,
        [],
        Filter: new ItemListFilter(null, null, null) { PricedBetween = (firstDay, today.AddDays(-2)) },
        Selection: (slugs, token) => purchaseHistoryQuery.GetItemsWithHistoryAsync(GameIdentifier, slugs, firstDay, today.AddDays(-2), token));

    /// <summary>
    /// Opens with a well-known item, or else with a valuable one, or else with one of the strongest moves, which are often items nobody
    /// knows. Of each kind the first with a long history is taken, or the one whose history is longest.
    /// </summary>
    private async Task OpenAsync(long amountCents, DateOnly firstDay, DateOnly today, CancellationToken cancellationToken)
    {
        var movers = RisenExamples.Concat(FallenExamples).Select(example => QueryHelpers.ParseQuery(example.Address)[ToolItemPicker.ItemField].ToString());
        var valuable = await itemPicker.GetMostValuableAsync(WithHistory(firstDay, today), options.Value.ValuableOpeningItems, cancellationToken);
        foreach (var candidates in new[] { GameSettings.OpeningItems, valuable, movers })
        {
            if (await OpenWithOneOfAsync(candidates, amountCents, firstDay, today, cancellationToken))
            {
                return;
            }
        }
    }

    private async Task<bool> OpenWithOneOfAsync(IEnumerable<string> candidates, long amountCents, DateOnly firstDay, DateOnly today, CancellationToken cancellationToken)
    {
        var wanted = today.AddDays(-options.Value.OpeningHistoryDays);
        (string Item, DateOnly Start)? longest = null;
        foreach (var example in candidates.Distinct(StringComparer.Ordinal))
        {
            ForgetFieldErrors();
            await AnswerAsync(example, amountCents, firstDay, today, cancellationToken);
            if (Outcome?.Purchase.Date is not { } start)
            {
                continue;
            }

            if (start <= wanted)
            {
                return true;
            }

            longest = longest is { } best && best.Start <= start ? best : (example, start);
        }

        if (longest is not { } found)
        {
            return false;
        }

        ForgetFieldErrors();
        await AnswerAsync(found.Item, amountCents, firstDay, today, cancellationToken);
        return true;
    }

    public static DateTimeOffset AsMoment(DateOnly date) => new(date.ToDateTime(TimeOnly.MinValue), TimeSpan.Zero);

    private async Task<IReadOnlyList<WhatIfPurchaseOutcome>> LoadExamplesAsync(MoversDirection direction, DateOnly firstDay, CancellationToken cancellationToken)
    {
        var movers = await moversQuery.GetAsync(GameSlug, ExampleWindowKey, direction, cancellationToken);
        if (movers?.CalculatedAtUtc is not { } calculatedAtUtc)
        {
            return [];
        }

        if (Metadata.ContentModifiedAtUtc is not { } updatedAt || updatedAt < calculatedAtUtc)
        {
            Metadata.ContentModifiedAtUtc = calculatedAtUtc;
        }

        var date = DateOnly.FromDateTime(calculatedAtUtc).AddDays(-ExampleDays);
        var examples = new List<WhatIfPurchaseOutcome>();
        foreach (var row in movers.Rows)
        {
            if (examples.Count == options.Value.ExamplesPerDirection)
            {
                break;
            }

            var days = await purchaseHistoryQuery.GetAsync(movers.Game.Identifier, row.VariantIdentifier, firstDay, cancellationToken);
            var outcome = Calculate(
                row.ItemName,
                row.ImageSourceUrl,
                itemUrl: null,
                BuildAddress(row.ItemSlug, row.VariantSlug, date, DefaultAmountCents),
                DefaultAmountCents,
                date,
                days);

            // The daily closes decide: an item they show moving the other way is no example of this direction.
            if (outcome is not null && (direction == MoversDirection.Gainers ? outcome.Result.ChangeCents > 0 : outcome.Result.ChangeCents < 0))
            {
                examples.Add(outcome with
                {
                    VariantLabel = string.Equals(row.ItemName, row.VariantLabel, StringComparison.Ordinal) ? null : row.VariantLabel,
                });
            }
        }

        return examples;
    }

    private async Task AnswerAsync(string asked, long amountCents, DateOnly firstDay, DateOnly today, CancellationToken cancellationToken)
    {
        (Item, Variant) = await FindVariantAsync(asked, cancellationToken);
        if (Item is not { } item || Variant is not { } variant)
        {
            AddFieldError(ToolItemPicker.ItemField, "ItemUnknown");
            return;
        }

        var days = await GetDaysAsync(item, variant, firstDay, cancellationToken);
        if (days.Count < 2 && !asked.Contains(VariantSeparator, StringComparison.Ordinal))
        {
            // Nobody asked for this version, so another one that has a history answers.
            foreach (var other in item.Variants.Where(candidate => candidate.Identifier != variant.Identifier))
            {
                if (await GetDaysAsync(item, other, firstDay, cancellationToken) is { Count: > 1 } found)
                {
                    (Variant, variant, days) = (other, other, found);
                    break;
                }
            }
        }

        // A jump on the last day may be one odd listing: nothing is worth that until a second day confirms it.
        if (days.Count > 2 && IsJump(days[^2].Close, days[^1].Close))
        {
            days = [.. days.SkipLast(1)];
        }

        // The last day is the latest price itself, so the day before it is the last one that can be bought on.
        if (days.Count < 2)
        {
            AddFieldError(ToolItemPicker.ItemField, "ItemWithoutHistory", item.Item.Name);
            return;
        }

        var purchase = DateOnly.TryParseExact(Request.Query[DateField], DateFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out var date)
            ? NearestDay(days, date)
            : ClearStart(days);
        var question = $"{item.Item.Slug}{VariantSeparator}{variant.Slug}";
        Outcome = Calculate(
            item.Item.Name,
            item.Item.ImageSourceUrl,
            item.IndexState == IndexState.Hidden ? null : $"/{GameSlug}/items/{item.Item.Slug}/",
            BuildAddress(item.Item.Slug, variant.Slug, purchase, amountCents),
            amountCents,
            purchase,
            days);
        if (Outcome is null)
        {
            return;
        }

        Day = (FormatField(purchase), FormatField(days[0].Date), FormatField(days[^2].Date));
        Amounts = [.. (GameSettings.AmountsCents.Count > 0 ? GameSettings.AmountsCents : options.Value.AmountsCents).Append(amountCents).Distinct().Order().Select(cents =>
            new ChoiceItem(formatter.FormatPrice(cents / 100m).Replace(".00", string.Empty, StringComparison.Ordinal), Address(purchase, cents), cents == amountCents, "nofollow"))];

        var periods = options.Value.PeriodDays
            .Where(period => today.AddDays(-period) >= days[0].Date)
            .Select(period => (Text: text[$"Period{period}"].Value, Date: NearestDay(days, today.AddDays(-period))))
            .ToList();
        if (periods.TrueForAll(period => period.Date != days[0].Date))
        {
            periods.Add((text["PeriodFirst"].Value, days[0].Date));
        }

        Periods = [.. periods.DistinctBy(period => period.Date).Select(period => new ChoiceItem(period.Text, Address(period.Date, amountCents), period.Date == purchase, "nofollow"))];
        Variants = [.. item.Variants
            .Where(candidate => candidate.ReferencePrice is not null)
            .Select(candidate => new ChoiceItem(candidate.Label, BuildAddress(item.Item.Slug, candidate.Slug, purchase, amountCents), candidate.Identifier == variant.Identifier, "nofollow"))];
        DescribePage(variant.ReferencePrice!.ObservedAtUtc);

        string Address(DateOnly day, long cents) => ToolItemPicker.Address(
            [new(ToolItemPicker.ItemField, question), new(DateField, FormatField(day)), new(AmountField, FormatAmount(cents))]);
    }

    /// <summary>
    /// The days a version can be bought on. The daily closes repeat the last known price for ever, so without a current price their
    /// end is not today's (PROD-5).
    /// </summary>
    private async Task<IReadOnlyList<PurchaseHistoryDayReadModel>> GetDaysAsync(ItemPageReadModel item, ItemPageVariantReadModel variant, DateOnly firstDay, CancellationToken cancellationToken) =>
        variant.ReferencePrice is null ? [] : await purchaseHistoryQuery.GetAsync(item.Game.Identifier, variant.Identifier, firstDay, cancellationToken);

    /// <summary>The first day with a price on or after a date, but never the last day of all.</summary>
    private static DateOnly NearestDay(IReadOnlyList<PurchaseHistoryDayReadModel> days, DateOnly date) =>
        days.Take(days.Count - 1).FirstOrDefault(day => day.Date >= date)?.Date ?? days[^2].Date;

    /// <summary>Whether a price moved further in one day than the configured limit.</summary>
    private bool IsJump(decimal before, decimal after)
    {
        var limit = 1m + (options.Value.MaximumDailyChangePercent / 100m);
        return after > before * limit || before > after * limit;
    }

    /// <summary>
    /// The day the page opens with: the first one after the last jump that is too large for one day. Such a jump is a wrong price
    /// far more often than a real one, and no example should rest on it.
    /// </summary>
    private DateOnly ClearStart(IReadOnlyList<PurchaseHistoryDayReadModel> days)
    {
        for (var index = days.Count - 1; index > 0; index--)
        {
            var (before, after) = (days[index - 1].Close, days[index].Close);
            if (IsJump(before, after))
            {
                return days[index].Date;
            }
        }

        return days[0].Date;
    }

    /// <summary>Finds the variant of <c>item-slug.variant-slug</c>, or the default one of an item slug or name.</summary>
    private async Task<(ItemPageReadModel? Item, ItemPageVariantReadModel? Variant)> FindVariantAsync(string asked, CancellationToken cancellationToken)
    {
        var parts = asked.Split(VariantSeparator);
        if (parts.Length == 2 && ToolInputReader.TryReadSlug(parts[0], out _) && ToolInputReader.TryReadSlug(parts[1], out var variantSlug))
        {
            var exact = await itemPageQuery.FindAsync(GameSlug, parts[0], cancellationToken);
            return (exact, exact?.Variants.FirstOrDefault(variant => string.Equals(variant.Slug, variantSlug, StringComparison.Ordinal)));
        }

        var item = await itemPageQuery.FindAsync(GameSlug, asked, cancellationToken);
        return (item, item?.DefaultVariant());
    }

    private static WhatIfPurchaseOutcome? Calculate(
        string itemName,
        string? imageKey,
        string? itemUrl,
        string address,
        long amountCents,
        DateOnly date,
        IReadOnlyList<PurchaseHistoryDayReadModel> days)
    {
        var held = days.SkipWhile(day => day.Date < date).ToList();
        return held.Count < 2 || held[0].Date != date
            ? null
            : new WhatIfPurchaseOutcome(itemName, imageKey, itemUrl, address, amountCents, held, WhatIfPurchaseCalculator.Calculate(amountCents, held[0].Close, held[^1].Close));
    }

    private static string BuildAddress(string itemSlug, string variantSlug, DateOnly date, long amountCents) =>
        QueryHelpers.AddQueryString(string.Empty, new Dictionary<string, string?>
        {
            [ToolItemPicker.ItemField] = $"{itemSlug}.{variantSlug}",
            [DateField] = FormatField(date),
            [AmountField] = FormatAmount(amountCents),
        });

    private static string FormatField(DateOnly date) => date.ToString(DateFormat, CultureInfo.InvariantCulture);

    private static string FormatAmount(long cents) => (cents / 100m).ToString("0.00", CultureInfo.InvariantCulture);
}
