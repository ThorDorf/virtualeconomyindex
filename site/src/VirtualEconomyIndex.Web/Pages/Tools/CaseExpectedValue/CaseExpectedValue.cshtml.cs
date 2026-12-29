using System.Globalization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.OutputCaching;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Queries;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Domain.Calculators.Shared;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Web.Components.Formatting;
using VirtualEconomyIndex.Web.Pages.Tools.Shared;
using VirtualEconomyIndex.Web.Seo;
using VirtualEconomyIndex.Worker.Jobs.ContainerValuationJob;

namespace VirtualEconomyIndex.Web.Pages.Tools.CaseExpectedValue;

/// <summary>
/// <c>/{gameSlug}/tools/case-expected-value/</c>: cost, expected value, return and chance of profit of opening a case
/// (task TLS-014). The key price default and the minimum priced shares are those of the nightly valuation job, so this page and
/// the case page differ only where an item has no current price.
/// </summary>
[OutputCache(PolicyName = OutputCachePolicyNames.Tool)]
public sealed class CaseExpectedValueModel(
    ToolPageContext context,
    IContainerListQuery containerListQuery,
    IContainerPageQuery containerPageQuery,
    IOptions<ContainerValuationJobOptions> valuationOptions,
    IDisplayFormatter formatter) : ToolPageModel(context)
{
    public const string Slug = "case-expected-value";
    public const string CaseField = "case";
    public const string QuantityField = "quantity";
    public const string CasePriceName = "case-price";
    public const string KeyPriceName = "key-price";
    internal const int MaximumContainers = 500;
    private const int MaximumQuantity = 10_000;

    /// <summary>How many of the contents are shown, the ones that add most to the value first; the case page has them all.</summary>
    private const int MaximumContents = 16;

    public override string ToolSlug => Slug;

    /// <summary>The numbers of openings to choose from.</summary>
    public IReadOnlyList<int> QuantityChoices { get; } = [1, 10, 100, 1000];

    public string? CaseSlug { get; private set; }

    /// <summary>The shelf of cases, newest first.</summary>
    public ToolStrip Strip { get; private set; } = new(string.Empty, [], [], null, string.Empty);

    /// <summary>The chosen container, or null when it is unknown.</summary>
    public ContainerPageReadModel? Container { get; private set; }

    public decimal? CasePrice { get; private set; }

    public decimal KeyPrice { get; private set; }

    public ToolPrice CasePriceField { get; private set; } = new(CasePriceName, string.Empty, string.Empty, 0);

    public ToolPrice KeyPriceField { get; private set; } = new(KeyPriceName, string.Empty, string.Empty, 0);

    public bool RequiresKey { get; private set; }

    public int Quantity { get; private set; } = 1;

    /// <summary>What can come out, the items that add most to the value first. An item without a price is left out.</summary>
    public IReadOnlyList<ToolStripItem> Contents { get; private set; } = [];

    /// <summary>
    /// The calculation; null when an input is wrong or the container has no published odds. Its expected value is null when
    /// too few items have a price, and it means nothing while <see cref="CasePrice"/> is null.
    /// </summary>
    public CaseExpectedValueResult? Result { get; private set; }

    public async Task<IActionResult> OnGetAsync(CancellationToken cancellationToken)
    {
        if (await PrepareToolPageAsync(cancellationToken) is { } notFound)
        {
            return notFound;
        }

        DescribePage();
        var list = await containerListQuery.GetAsync(GameSlug, ContainerListSort.ReleasedOnDescending, new PagedRequest(1, MaximumContainers), cancellationToken);
        var cases = (list?.Containers ?? []).Where(container => container.ContainerType == ContainerType.Case).ToList();

        // The newest case that can be valued: a case released today has too few prices to show anything useful.
        CaseSlug = Request.Query[CaseField].ToString() is { Length: > 0 } asked
            ? asked
            : (cases.FirstOrDefault(container => container.ExpectedValue is not null) ?? cases.FirstOrDefault())?.Slug;
        var isQuantityValid = ToolInputReader.TryReadInteger(Request.Query[QuantityField], 1, MaximumQuantity, 1, out var quantity);
        Quantity = isQuantityValid ? quantity : 1;
        Strip = new ToolStrip(
            Localise("StripLabel"),
            [.. cases.Select(container => new ToolStripItem(
                container.Slug,
                container.ItemName,
                ToolItemPicker.Address([new(CaseField, container.Slug), .. QuantityFields(Quantity)]),
                container.ImageSourceUrl,
                container.ReferencePrice is { } price ? formatter.FormatPrice(price.Amount) : null,
                container.Slug == CaseSlug))],
            [],
            null,
            Slug);
        if (CaseSlug is null)
        {
            return Page();
        }

        Container = ToolInputReader.TryReadSlug(CaseSlug, out var slug)
            ? await containerPageQuery.GetAsync(GameSlug, slug, cancellationToken)
            : null;
        if (Container is null)
        {
            AddFieldError(CaseField, "CaseUnknown");
            return Page();
        }

        if (!isQuantityValid)
        {
            AddFieldError(QuantityField, "QuantityInvalid");
        }

        var attributes = GameAttributeSerializer.Deserialize<CounterStrike2ContainerAttributes>(Container.Container.AttributesJson)
            ?? new CounterStrike2ContainerAttributes(0m, Container.Key is not null);
        RequiresKey = attributes.RequiresKey;
        var currentKeyPrice = RequiresKey ? valuationOptions.Value.KeyPrice : 0m;
        (CasePrice, CasePriceField) = ReadPrice(CasePriceName, Container.ReferencePrice?.Amount, MoneyAmountParser.MinimumCents, "CasePriceLabel", "CasePriceInvalid");
        (var keyPrice, KeyPriceField) = ReadPrice(KeyPriceName, currentKeyPrice, 0, "KeyPriceLabel", "KeyPriceInvalid");
        KeyPrice = keyPrice ?? 0m;
        if (HasFieldErrors)
        {
            return Page();
        }

        if (ToolPriceScale.IsFormRequest(Request.Query))
        {
            return Redirect(Metadata.CanonicalPath + AddressOfQuantity(Quantity));
        }

        Result = CaseExpectedValueCalculation.Calculate(
            Container,
            attributes,
            (CasePrice ?? 0m) + KeyPrice,
            valuationOptions.Value.MinimumPricedSharePercent / 100m,
            valuationOptions.Value.MinimumPricedSharePercentPerRarity / 100m);
        Contents = BuildContents(Container, Result);
        if (Container.ReferencePrice is { } reference)
        {
            DescribePage(reference.ObservedAtUtc);
        }

        if (Container.DefaultVariant is { } variant)
        {
            Shops = await Context.Shops.FindAsync(GameSlug, Container.Container.Slug, variant.Identifier, variant.Slug, Container.ReferencePrice?.Amount, cancellationToken);
        }

        return Page();
    }

    /// <summary>The same case and prices for another number of openings. Only a price that is not the current one is in the address.</summary>
    public string AddressOfQuantity(int quantity)
    {
        var fields = new List<KeyValuePair<string, string>> { new(CaseField, CaseSlug!) };
        AddPrice(CasePriceField, Container?.ReferencePrice?.Amount);
        if (RequiresKey)
        {
            AddPrice(KeyPriceField, valuationOptions.Value.KeyPrice);
        }

        fields.AddRange(QuantityFields(quantity));
        return ToolItemPicker.Address(fields);

        void AddPrice(ToolPrice price, decimal? current)
        {
            if (price.Text.Length > 0 && (current is null || price.Text != ToolPriceScale.TextOf(CentRounding.RoundHalfUp(current.Value * 100m))))
            {
                fields.Add(new(price.Name, price.Text));
            }
        }
    }

    private static KeyValuePair<string, string>[] QuantityFields(int quantity) =>
        quantity == 1 ? [] : [new(QuantityField, quantity.ToString(CultureInfo.InvariantCulture))];

    /// <summary>The entered price, or the current one when none was entered.</summary>
    private (decimal? Price, ToolPrice Field) ReadPrice(string name, decimal? current, long minimumCents, string labelKey, string messageKey)
    {
        var text = ToolPriceScale.Read(Request.Query, name);
        if (string.IsNullOrEmpty(text))
        {
            if (current is null)
            {
                return (null, new ToolPrice(name, Localise(labelKey), string.Empty, 0));
            }

            text = ToolPriceScale.TextOf(CentRounding.RoundHalfUp(current.Value * 100m));
        }

        var isValid = ToolInputReader.TryReadMoney(text, minimumCents, out var cents);
        if (!isValid)
        {
            AddFieldError(name, messageKey);
        }

        var position = ToolPriceScale.PositionOf(cents);
        var (lowest, highest) = ToolPriceScale.Around(current is { } known ? CentRounding.RoundHalfUp(known * 100m) : cents, position);
        return (isValid ? cents / 100m : null, new ToolPrice(name, Localise(labelKey), text, position, FieldErrors.GetValueOrDefault(name), lowest, highest));
    }

    private List<ToolStripItem> BuildContents(ContainerPageReadModel container, CaseExpectedValueResult? result)
    {
        var items = container.Tiers.SelectMany(tier => tier.Items).ToDictionary(item => item.Identifier);
        return (result?.Contributions ?? [])
            .Where(contribution => contribution.Value is not null && items.ContainsKey(contribution.ItemIdentifier))
            .OrderByDescending(contribution => contribution.Contribution)
            .Take(MaximumContents)
            .Select(contribution =>
            {
                var item = items[contribution.ItemIdentifier];
                return new ToolStripItem(
                    item.Slug,
                    item.Name,
                    $"/{GameSlug}/items/{item.Slug}/",
                    item.ImageSourceUrl,
                    formatter.FormatPrice(contribution.Value!.Value),
                    Chance: new ToolChance(contribution.Probability * 100m, Localise("ChanceOf", formatter.FormatSharePercent(contribution.Probability * 100m))));
            })
            .ToList();
    }
}
