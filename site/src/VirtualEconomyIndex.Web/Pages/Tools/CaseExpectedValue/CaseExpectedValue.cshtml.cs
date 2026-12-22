using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.OutputCaching;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Queries;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Domain.Calculators.Shared;
using VirtualEconomyIndex.Domain.Catalogue;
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
    IOptions<ContainerValuationJobOptions> valuationOptions) : ToolPageModel(context)
{
    public const string Slug = "case-expected-value";
    private const int MaximumContainers = 500;
    private const int MaximumQuantity = 10_000;

    public override string ToolSlug => Slug;

    [BindProperty(SupportsGet = true, Name = "case")]
    public string? CaseSlug { get; set; }

    [BindProperty(SupportsGet = true, Name = "case-price")]
    public string? CasePriceText { get; set; }

    [BindProperty(SupportsGet = true, Name = "key-price")]
    public string? KeyPriceText { get; set; }

    [BindProperty(SupportsGet = true, Name = "quantity")]
    public string? QuantityText { get; set; }

    /// <summary>The cases to choose from by slug and name, newest first.</summary>
    public IReadOnlyList<(string Slug, string Name)> Cases { get; private set; } = [];

    /// <summary>The chosen container, or null when it is unknown.</summary>
    public ContainerPageReadModel? Container { get; private set; }

    public decimal? CasePrice { get; private set; }

    public decimal KeyPrice { get; private set; }

    public bool RequiresKey { get; private set; }

    public int Quantity { get; private set; }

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
        QuantityText ??= "1";

        var list = await containerListQuery.GetAsync(GameSlug, ContainerListSort.ReleasedOnDescending, new PagedRequest(1, MaximumContainers), cancellationToken);
        var cases = (list?.Containers ?? []).Where(container => container.ContainerType == ContainerType.Case).ToList();
        Cases = cases.Select(container => (container.Slug, container.ItemName)).ToList();

        // The newest case that can be valued: a case released today has too few prices to show anything useful.
        CaseSlug ??= (cases.FirstOrDefault(container => container.ExpectedValue is not null) ?? cases.FirstOrDefault())?.Slug;
        if (CaseSlug is null)
        {
            return Page();
        }

        Container = ToolInputReader.TryReadSlug(CaseSlug, out var slug)
            ? await containerPageQuery.GetAsync(GameSlug, slug, cancellationToken)
            : null;
        if (Container is null)
        {
            AddFieldError("case", "CaseUnknown");
        }
        else if (Cases.All(entry => entry.Slug != slug))
        {
            Cases = [(slug, Container.Container.Name), .. Cases];
        }

        var casePrice = ReadOptionalPrice("case-price", CasePriceText, MoneyAmountParser.MinimumCents, "CasePriceInvalid");
        var keyPrice = ReadOptionalPrice("key-price", KeyPriceText, 0, "KeyPriceInvalid");
        if (!ToolInputReader.TryReadInteger(QuantityText, 1, MaximumQuantity, 1, out var quantity))
        {
            AddFieldError("quantity", "QuantityInvalid");
        }

        Quantity = quantity;
        if (Container is null || HasFieldErrors)
        {
            return Page();
        }

        var attributes = GameAttributeSerializer.Deserialize<CounterStrike2ContainerAttributes>(Container.Container.AttributesJson)
            ?? new CounterStrike2ContainerAttributes(0m, Container.Key is not null);
        RequiresKey = attributes.RequiresKey;
        CasePrice = casePrice ?? Container.ReferencePrice?.Amount;
        KeyPrice = keyPrice ?? (RequiresKey ? Container.Key?.ReferencePrice?.Amount ?? valuationOptions.Value.DefaultKeyPrice : 0m);
        Result = CaseExpectedValueCalculation.Calculate(
            Container,
            attributes,
            (CasePrice ?? 0m) + KeyPrice,
            valuationOptions.Value.MinimumPricedSharePercent / 100m,
            valuationOptions.Value.MinimumPricedSharePercentPerRarity / 100m);
        if (Container.ReferencePrice is { } reference)
        {
            DescribePage(reference.ObservedAtUtc);
        }

        return Page();
    }

    private decimal? ReadOptionalPrice(string fieldName, string? text, long minimumCents, string messageKey)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return null;
        }

        if (!ToolInputReader.TryReadMoney(text, minimumCents, out var cents))
        {
            AddFieldError(fieldName, messageKey);
            return null;
        }

        return cents / 100m;
    }
}
