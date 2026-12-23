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
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Domain.Indexes;
using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Web.Components.Breadcrumb;
using VirtualEconomyIndex.Domain.Slugs;
using VirtualEconomyIndex.Web.Components.ChoiceControl;
using VirtualEconomyIndex.Web.Components.Formatting;
using VirtualEconomyIndex.Web.Components.Layout;
using VirtualEconomyIndex.Web.Pages.Tools.Shared;
using VirtualEconomyIndex.Web.Seo;
using VirtualEconomyIndex.Web.Seo.StructuredData.Core;

namespace VirtualEconomyIndex.Web.Pages.Tools.WhatIfPurchase;

/// <summary>
/// <c>/{gameSlug}/tools/what-if-you-had-bought/</c>: what an amount spent on an item on a past day is worth at the latest price
/// (task TLS-021). The bare address shows examples taken from the movers snapshots; an address with a question is an answer that
/// can be shared and is never indexed.
/// </summary>
[OutputCache(PolicyName = OutputCachePolicyNames.Tool)]
public sealed class WhatIfPurchaseModel(
    ToolPageContext context,
    IItemPageQuery itemPageQuery,
    IPurchaseHistoryQuery purchaseHistoryQuery,
    IMoversQuery moversQuery,
    IWebPageNodeBuilder webPageNodeBuilder,
    IDisplayFormatter formatter,
    TimeProvider timeProvider,
    IOptions<WhatIfPurchaseOptions> options,
    IStringLocalizer<WhatIfPurchaseModel> text) : ToolPageModel(context)
{
    public const string Slug = "what-if-you-had-bought";
    public const string ItemField = "item";
    public const string DateField = "date";
    public const string AmountField = "amount";

    private const string DateFormat = "yyyy-MM-dd";
    private const int MaximumItemTextLength = 120;

    /// <summary>Stands between item and variant in a name, and is read back when the form sends that name.</summary>
    private const string VariantSeparator = ", ";

    /// <summary>The examples follow the movers of this window, so their purchase lies as many days back.</summary>
    private const string ExampleWindowKey = MoversWindowKeys.Days30;
    private const int ExampleDays = 30;

    private readonly Dictionary<string, string> errors = new(StringComparer.Ordinal);

    public override string ToolSlug => Slug;

    [BindProperty(SupportsGet = true, Name = ItemField)]
    public string? Item { get; set; }

    [BindProperty(SupportsGet = true, Name = DateField)]
    public string? Date { get; set; }

    [BindProperty(SupportsGet = true, Name = AmountField)]
    public string? Amount { get; set; }

    /// <summary>The message of each field that is wrong.</summary>
    public IReadOnlyDictionary<string, string> Errors => errors;

    public int MaximumDays => options.Value.MaximumDays;

    /// <summary>The amount of the examples, in dollars.</summary>
    public decimal DefaultAmount => options.Value.DefaultAmountCents / 100m;

    public string EarliestDate { get; private set; } = string.Empty;

    public string LatestDate { get; private set; } = string.Empty;

    /// <summary>The breadcrumb as the stage prints it.</summary>
    public IReadOnlyList<BreadcrumbItem> Trail => [.. Metadata.Breadcrumb.Select(entry => new BreadcrumbItem(entry.Text, entry.Path))];

    /// <summary>When the price at the end of the graph was calculated; null without an answer.</summary>
    public DateTimeOffset? PriceUpdatedAt =>
        Metadata.ContentModifiedAtUtc is { } updatedAt ? new DateTimeOffset(DateTime.SpecifyKind(updatedAt, DateTimeKind.Utc)) : null;

    /// <summary>The answer, or null when a field is wrong or nothing is asked and there is no example.</summary>
    public WhatIfPurchaseOutcome? Outcome { get; private set; }

    /// <summary>The same question for every version of the item that has a price, the asked one included.</summary>
    public IReadOnlyList<ChoiceItem> Variants { get; private set; } = [];

    /// <summary>Whether <see cref="Outcome"/> is an example of ours and not the answer to a question.</summary>
    public bool IsExample { get; private set; }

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

        var today = DateOnly.FromDateTime(timeProvider.GetUtcNow().UtcDateTime);
        var firstDay = today.AddDays(-options.Value.MaximumDays);
        EarliestDate = FormatField(firstDay);
        LatestDate = FormatField(today.AddDays(-1));
        Metadata.Title = text["Title"].Value;
        Metadata.Description = text["Description"].Value;

        RisenExamples = await LoadExamplesAsync(MoversDirection.Gainers, firstDay, cancellationToken);
        FallenExamples = await LoadExamplesAsync(MoversDirection.Losers, firstDay, cancellationToken);
        if (!Request.Query.ContainsKey(ItemField) && !Request.Query.ContainsKey(DateField) && !Request.Query.ContainsKey(AmountField))
        {
            ShowStrongestExample(today);
        }
        else
        {
            Metadata.IndexState = IndexState.NoIndex;
            await AnswerAsync(firstDay, today, cancellationToken);
        }

        Metadata.StructuredData.Add(webPageNodeBuilder.Build(Metadata));
        ViewData[LayoutViewDataKeys.Title] = Metadata.Title;
        ViewData[LayoutViewDataKeys.PageType] = ToolPageModel.PageType;
        return Page();
    }

    public static DateTimeOffset AsMoment(DateOnly date) => new(date.ToDateTime(TimeOnly.MinValue), TimeSpan.Zero);

    private void ShowStrongestExample(DateOnly today)
    {
        // The form starts with the strongest move, whether it went up or down.
        Outcome = RisenExamples.Concat(FallenExamples).MaxBy(example => Math.Abs(example.Result.ChangePercent));
        if (Outcome is not null)
        {
            var question = QueryHelpers.ParseQuery(Outcome.Address);
            IsExample = true;
            Item = FieldTextFor(Outcome);
            Date = question[DateField];
            Amount = question[AmountField];
        }
        else
        {
            Date = FormatField(today.AddDays(-ExampleDays));
            Amount = FormatAmount(options.Value.DefaultAmountCents);
        }
    }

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
                NameOf(row.ItemName, row.VariantLabel),
                row.ImageSourceUrl,
                itemUrl: null,
                BuildAddress(row.ItemSlug, row.VariantSlug, date, options.Value.DefaultAmountCents),
                options.Value.DefaultAmountCents,
                date,
                days);

            // The daily closes decide: an item they show moving the other way is no example of this direction.
            if (outcome is not null && (direction == MoversDirection.Gainers ? outcome.Result.ChangeCents > 0 : outcome.Result.ChangeCents < 0))
            {
                examples.Add(outcome with
                {
                    CardName = row.ItemName,
                    VariantLabel = string.Equals(row.ItemName, row.VariantLabel, StringComparison.Ordinal) ? null : row.VariantLabel,
                });
            }
        }

        return examples;
    }

    private async Task AnswerAsync(DateOnly firstDay, DateOnly today, CancellationToken cancellationToken)
    {
        // A field left empty arrives as null and is an error; only a field the address does not have gets a default.
        Date ??= Request.Query.ContainsKey(DateField) ? string.Empty : FormatField(today.AddDays(-ExampleDays));
        Amount ??= Request.Query.ContainsKey(AmountField) ? string.Empty : FormatAmount(options.Value.DefaultAmountCents);

        if (!ToolInputReader.TryReadMoney(Amount, MoneyAmountParser.MinimumCents, out var amountCents))
        {
            errors[AmountField] = text["AmountInvalid", formatter.FormatPrice(MoneyAmountParser.MinimumCents / 100m), formatter.FormatPrice(MoneyAmountParser.MaximumCents / 100m)].Value;
        }

        if (!DateOnly.TryParseExact(Date.Trim(), DateFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out var date))
        {
            errors[DateField] = text["DateInvalid"].Value;
        }
        else if (date < firstDay)
        {
            errors[DateField] = text["DateTooEarly", FormatDate(firstDay)].Value;
        }
        else if (date >= today)
        {
            errors[DateField] = text["DateNotPast"].Value;
        }

        var (item, variant) = await FindVariantAsync(cancellationToken);
        if (item is null || variant is null)
        {
            errors[ItemField] = text[string.IsNullOrWhiteSpace(Item) ? "ItemMissing" : "ItemUnknown"].Value;
        }
        else if (variant.ReferencePrice is null)
        {
            // The daily closes repeat the last known price for ever, so without a current price their end is not today's (PROD-5).
            errors[ItemField] = text["ItemWithoutPrice"].Value;
        }

        if (errors.Count > 0)
        {
            return;
        }

        var days = await purchaseHistoryQuery.GetAsync(item!.Game.Identifier, variant!.Identifier, firstDay, cancellationToken);
        Outcome = Calculate(
            NameOf(item.Item.Name, variant.Label),
            item.Item.ImageSourceUrl,
            item.IndexState == IndexState.Hidden ? null : $"/{GameSlug}/items/{item.Item.Slug}/",
            BuildAddress(item.Item.Slug, variant.Slug, date, amountCents),
            amountCents,
            date,
            days);
        if (Outcome is null)
        {
            ExplainMissingDay(date, days);
            return;
        }

        Metadata.ContentModifiedAtUtc = variant.ReferencePrice!.ObservedAtUtc;
        Item = FieldTextFor(Outcome);
        Variants = item.Variants
            .Where(candidate => candidate.ReferencePrice is not null)
            .Select(candidate => new ChoiceItem(candidate.Label, BuildAddress(item.Item.Slug, candidate.Slug, date, amountCents), candidate.Identifier == variant.Identifier))
            .ToList();
        Metadata.Title = text["ResultTitle", formatter.FormatPrice(amountCents / 100m), Outcome.ItemName].Value;
        Metadata.Description = text[
            "ResultDescription",
            formatter.FormatPrice(amountCents / 100m),
            Outcome.ItemName,
            FormatDate(Outcome.Purchase.Date),
            formatter.FormatPrice(Outcome.Result.WorthCents / 100m),
            FormatDate(Outcome.Latest.Date)].Value;
    }

    /// <summary>
    /// Finds the variant of <c>item-slug.variant-slug</c>, which the suggestions fill in, or of "item name, variant", which the
    /// form starts with, or the default variant of an item slug or item name, which a visitor types.
    /// </summary>
    private async Task<(ItemPageReadModel? Item, ItemPageVariantReadModel? Variant)> FindVariantAsync(CancellationToken cancellationToken)
    {
        var typed = Item?.Trim() ?? string.Empty;
        if (typed.Length is 0 or > MaximumItemTextLength)
        {
            return (null, null);
        }

        var parts = typed.Split('.');
        if (parts.Length == 2 && ToolInputReader.TryReadSlug(parts[0], out var itemSlug) && ToolInputReader.TryReadSlug(parts[1], out var variantSlug))
        {
            var exact = await itemPageQuery.GetAsync(GameSlug, itemSlug, cancellationToken);
            return (exact, exact?.Variants.FirstOrDefault(variant => string.Equals(variant.Slug, variantSlug, StringComparison.Ordinal)));
        }

        var item = await FindItemByNameAsync(typed, cancellationToken);
        if (item is null && typed.LastIndexOf(VariantSeparator, StringComparison.Ordinal) is > 0 and var separator)
        {
            var label = typed[(separator + VariantSeparator.Length)..];
            var named = await FindItemByNameAsync(typed[..separator], cancellationToken);
            return (named, named?.Variants.FirstOrDefault(variant => string.Equals(variant.Label, label, StringComparison.OrdinalIgnoreCase)));
        }

        var variants = item?.Variants ?? [];
        return (item, variants.FirstOrDefault(variant => variant.Identifier == item!.DefaultVariantIdentifier) ?? (variants.Count > 0 ? variants[0] : null));
    }

    /// <summary>The name of the answer, or its slugs when the name alone would lead to another item with the same slug.</summary>
    private static string FieldTextFor(WhatIfPurchaseOutcome outcome)
    {
        var name = outcome.ItemName;
        var slugs = QueryHelpers.ParseQuery(outcome.Address)[ItemField].ToString();
        var separator = name.LastIndexOf(VariantSeparator, StringComparison.Ordinal);
        var itemName = separator > 0 ? name[..separator] : name;
        return string.Equals(SlugGenerator.Generate(itemName, nameof(Item), 0).Value, slugs.Split('.')[0], StringComparison.Ordinal) ? name : slugs;
    }

    private Task<ItemPageReadModel?> FindItemByNameAsync(string name, CancellationToken cancellationToken) =>
        itemPageQuery.GetAsync(GameSlug, SlugGenerator.Generate(name, nameof(Item), 0).Value, cancellationToken);

    private void ExplainMissingDay(DateOnly date, IReadOnlyList<PurchaseHistoryDayReadModel> days)
    {
        if (days.Count < 2)
        {
            errors[ItemField] = text["ItemWithoutHistory"].Value;
            return;
        }

        // The last day is the latest price itself, so the day before it is the last one that can be bought on.
        var before = days.LastOrDefault(day => day.Date < date && day != days[^1]);
        var after = days.FirstOrDefault(day => day.Date > date && day != days[^1]);
        errors[DateField] = (before, after) switch
        {
            (null, { } first) => text["DateBeforeFirst", FormatDate(first.Date)].Value,
            ({ } last, null) => text["DateAfterLast", FormatDate(last.Date)].Value,
            _ => text["DateWithoutPrice", FormatDate(date), FormatDate(before!.Date), FormatDate(after!.Date)].Value,
        };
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
            [ItemField] = $"{itemSlug}.{variantSlug}",
            [DateField] = FormatField(date),
            [AmountField] = FormatAmount(amountCents),
        });

    private static string NameOf(string itemName, string variantLabel) =>
        VariantLabels.Shown(variantLabel) is null || string.Equals(itemName, variantLabel, StringComparison.Ordinal) ? itemName : itemName + VariantSeparator + variantLabel;

    private string FormatDate(DateOnly date) => formatter.FormatDate(AsMoment(date));

    private static string FormatField(DateOnly date) => date.ToString(DateFormat, CultureInfo.InvariantCulture);

    private static string FormatAmount(long cents) => (cents / 100m).ToString("0.00", CultureInfo.InvariantCulture);
}
