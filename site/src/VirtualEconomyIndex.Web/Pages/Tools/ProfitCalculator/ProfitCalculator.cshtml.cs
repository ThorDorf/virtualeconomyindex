using System.ComponentModel.DataAnnotations;
using System.Globalization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.OutputCaching;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Queries;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Domain.Calculators.MarketplaceProfit;
using VirtualEconomyIndex.Domain.Calculators.Shared;
using VirtualEconomyIndex.Domain.Calculators.SteamMarketFee;
using VirtualEconomyIndex.Domain.Slugs;
using VirtualEconomyIndex.Web.Components.Formatting;
using VirtualEconomyIndex.Web.Pages.Tools.Shared;
using VirtualEconomyIndex.Web.Pages.Tools.Shared.MarketplaceFees;
using VirtualEconomyIndex.Web.Seo;

namespace VirtualEconomyIndex.Web.Pages.Tools.ProfitCalculator;

/// <summary><c>/{gameSlug}/tools/profit-calculator/</c>: what is left after every fee when an item is bought on one marketplace and sold on another (task TLS-011).</summary>
[OutputCache(PolicyName = OutputCachePolicyNames.Tool)]
public sealed class ProfitCalculatorModel(
    ToolPageContext context,
    IToolMarketplaceFeeProvider feeProvider,
    ICalculatorPricesQuery calculatorPricesQuery,
    IItemPageQuery itemPageQuery,
    IDisplayFormatter formatter,
    IOptions<SteamMarketFeeOptions> steamFeeOptions) : ToolPageModel(context)
{
    public const string Slug = "profit-calculator";
    private const int MaximumItemTextLength = 80;

    public override string ToolSlug => Slug;

    [BindProperty(SupportsGet = true, Name = "buy")]
    public string? Buy { get; set; }

    [BindProperty(SupportsGet = true, Name = "sell")]
    public string? Sell { get; set; }

    [BindProperty(SupportsGet = true, Name = "buy-price")]
    [DisplayFormat(ConvertEmptyStringToNull = false)]
    public string? BuyPrice { get; set; }

    [BindProperty(SupportsGet = true, Name = "sell-price")]
    [DisplayFormat(ConvertEmptyStringToNull = false)]
    public string? SellPrice { get; set; }

    [BindProperty(SupportsGet = true, Name = "item")]
    public string? Item { get; set; }

    [BindProperty(SupportsGet = true, Name = "include-withdrawal")]
    public string? IncludeWithdrawalText { get; set; }

    [BindProperty(SupportsGet = true, Name = "quantity")]
    public string? Quantity { get; set; }

    public IReadOnlyList<ToolMarketplaceFee> Marketplaces { get; } = feeProvider.GetAll();

    public SteamMarketFeeRates SteamRates { get; } = steamFeeOptions.Value.ToRates();

    public bool IncludeWithdrawal => IncludeWithdrawalText is "on" or "true" or "1";

    public ToolMarketplaceFee? BuyMarketplace { get; private set; }

    public ToolMarketplaceFee? SellMarketplace { get; private set; }

    /// <summary>The variant whose current prices filled an empty price field, or null.</summary>
    public CalculatorPricesVariantReadModel? PricedVariant { get; private set; }

    public MarketplaceProfitInput? Input { get; private set; }

    /// <summary>The result, or null when an input is wrong.</summary>
    public MarketplaceProfitResult? Result { get; private set; }

    public async Task<IActionResult> OnGetAsync(CancellationToken cancellationToken)
    {
        if (await PrepareToolPageAsync(cancellationToken) is { } notFound)
        {
            return notFound;
        }

        DescribePage();
        if (Marketplaces.Count == 0)
        {
            return Page();
        }

        // A link that names an item but no price asks for the current prices.
        var isItemGiven = !string.IsNullOrWhiteSpace(Item);
        var confirmedFirst = Marketplaces.OrderByDescending(marketplace => marketplace.IsConfirmed).ToList();
        Buy ??= confirmedFirst[0].Slug;
        Sell ??= confirmedFirst[Math.Min(1, confirmedFirst.Count - 1)].Slug;
        BuyPrice ??= isItemGiven ? string.Empty : "50.00";
        SellPrice ??= isItemGiven ? string.Empty : "56.00";
        Quantity ??= "1";

        BuyMarketplace = feeProvider.FindBySlug(Buy);
        SellMarketplace = feeProvider.FindBySlug(Sell);
        if (BuyMarketplace is null)
        {
            AddFieldError("buy", "MarketplaceUnknown");
        }

        if (SellMarketplace is null)
        {
            AddFieldError("sell", "MarketplaceUnknown");
        }

        if (isItemGiven)
        {
            await FillPricesAsync(cancellationToken);
        }

        var buyPriceCents = ReadPrice("buy-price", BuyPrice, BuyMarketplace);
        var sellPriceCents = ReadPrice("sell-price", SellPrice, SellMarketplace);
        if (!ToolInputReader.TryReadInteger(Quantity, MarketplaceProfitCalculator.MinimumQuantity, MarketplaceProfitCalculator.MaximumQuantity, 1, out var quantity))
        {
            AddFieldError("quantity", "QuantityInvalid");
        }

        if (!HasFieldErrors)
        {
            Input = new MarketplaceProfitInput(
                buyPriceCents,
                sellPriceCents,
                BuyMarketplace!.Schedule,
                SellMarketplace!.Schedule,
                IncludeWithdrawal,
                quantity,
                SteamRates);
            Result = MarketplaceProfitCalculator.Calculate(Input);
        }

        return Page();
    }

    private long ReadPrice(string fieldName, string? text, ToolMarketplaceFee? marketplace)
    {
        if (FieldErrors.ContainsKey(fieldName))
        {
            return 0;
        }

        if (!ToolInputReader.TryReadMoney(text, MoneyAmountParser.MinimumCents, out var cents))
        {
            AddFieldError(fieldName, "PriceInvalid");
            return 0;
        }

        var steamMinimumCents = SteamMarketFeeCalculator.MinimumBuyerPriceCents(SteamRates);
        if (marketplace?.Schedule.FeeModel == MarketplaceFeeModel.SteamExact && cents < steamMinimumCents)
        {
            AddFieldError(fieldName, "SteamPriceTooLow", formatter.FormatPrice(steamMinimumCents / 100m));
        }

        return cents;
    }

    /// <summary>Checks the item, and fills each empty price field with the lowest ask of the item on that side's marketplace.</summary>
    private async Task FillPricesAsync(CancellationToken cancellationToken)
    {
        // A visitor without the suggestions script types the name, not the slug.
        var name = Item!.Trim();
        var item = name.Length <= MaximumItemTextLength && ReadItemSlug(name) is { } itemSlug
            ? await itemPageQuery.GetAsync(GameSlug, itemSlug, cancellationToken)
            : null;
        var variantIdentifier = item?.DefaultVariantIdentifier ?? (item is { Variants.Count: > 0 } ? item.Variants[0].Identifier : null);
        if (variantIdentifier is null)
        {
            AddFieldError("item", "ItemUnknown");
            return;
        }

        var isBuyPriceEmpty = string.IsNullOrWhiteSpace(BuyPrice);
        var isSellPriceEmpty = string.IsNullOrWhiteSpace(SellPrice);
        if (!isBuyPriceEmpty && !isSellPriceEmpty)
        {
            return;
        }

        var prices = await calculatorPricesQuery.GetAsync(new CalculatorPricesRequest(GameSlug, [variantIdentifier.Value], []), cancellationToken);
        var variant = prices is { Variants.Count: > 0 } ? prices.Variants[0] : null;
        if (isBuyPriceEmpty)
        {
            BuyPrice = FillPrice("buy-price", variant, BuyMarketplace);
        }

        if (isSellPriceEmpty)
        {
            SellPrice = FillPrice("sell-price", variant, SellMarketplace);
        }
    }

    /// <summary>The slug of a typed name, or null when the text holds something that is no character.</summary>
    private static string? ReadItemSlug(string name)
    {
        try
        {
            return SlugGenerator.Generate(name, nameof(Item), 0).Value;
        }
        catch (ArgumentException)
        {
            return null;
        }
    }

    private string FillPrice(string fieldName, CalculatorPricesVariantReadModel? variant, ToolMarketplaceFee? marketplace)
    {
        if (marketplace is null)
        {
            return string.Empty;
        }

        var ask = variant?.Marketplaces
            .FirstOrDefault(price => string.Equals(price.MarketplaceSlug, marketplace.Slug, StringComparison.Ordinal))?.LowestAsk;
        if (ask is null)
        {
            AddFieldError(fieldName, "NoCurrentPrice", marketplace.Name);
            return string.Empty;
        }

        PricedVariant = variant;
        if (Metadata.ContentModifiedAtUtc is null || ask.ObservedAtUtc > Metadata.ContentModifiedAtUtc)
        {
            Metadata.ContentModifiedAtUtc = ask.ObservedAtUtc;
        }

        // The field shows the text of the request unless it is forgotten.
        ModelState.Remove(fieldName);
        return Math.Round(ask.Amount, 2, MidpointRounding.AwayFromZero).ToString("0.00", CultureInfo.InvariantCulture);
    }
}
