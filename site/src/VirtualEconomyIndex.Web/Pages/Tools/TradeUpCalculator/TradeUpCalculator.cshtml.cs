using System.Globalization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.OutputCaching;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Queries;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Data.Queries.Pricing;
using VirtualEconomyIndex.Domain.Calculators.FloatRange;
using VirtualEconomyIndex.Domain.Calculators.Shared;
using VirtualEconomyIndex.Domain.Calculators.TradeUpContract;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Domain.Slugs;
using VirtualEconomyIndex.Web.Components.ChoiceControl;
using VirtualEconomyIndex.Web.Components.Formatting;
using VirtualEconomyIndex.Web.Features.Affiliates.Links;
using VirtualEconomyIndex.Web.Features.Affiliates.Redirect;
using VirtualEconomyIndex.Web.Features.Images;
using VirtualEconomyIndex.Web.Pages.Tools.Shared;
using VirtualEconomyIndex.Web.Pages.Tools.Shared.MarketplaceFees;
using VirtualEconomyIndex.Web.Seo;
using ContractCalculator = VirtualEconomyIndex.Domain.Calculators.TradeUpContract.TradeUpCalculator;

namespace VirtualEconomyIndex.Web.Pages.Tools.TradeUpCalculator;

/// <summary>
/// <c>/{gameSlug}/tools/trade-up-calculator/</c> (task TLS-018). The form sends three fields per row; a contract without
/// errors is answered with a redirect to the compact form <c>i1={item}.{variant}:{float}:{price}:{count}</c>, which is the link
/// people share. An empty price means the reference price at the time the link is opened;
/// a price in the link stands visibly in its field. A link without counts has one row per skin.
/// Five Covert skins make a contract for a knife or gloves, ten of any other rarity one for a better skin.
/// </summary>
[OutputCache(PolicyName = OutputCachePolicyNames.Tool)]
public sealed class TradeUpCalculatorModel(
    ToolPageContext context,
    ITradeUpContractQuery contractQuery,
    TradeUpOffers skinOffers,
    IMarketplaceComparisonQuery comparisonQuery,
    IOutboundMarketplaceLinkBuilder linkBuilder,
    IStringLocalizer<TradeUpCalculatorModel> text,
    IDisplayFormatter formatter,
    IOptions<TradeUpCalculatorOptions> options,
    IOptions<SteamMarketFeeOptions> steamMarketFeeOptions,
    IToolMarketplaceFeeProvider marketplaceFees,
    IItemPictureColour pictureColour) : ToolPageModel(context)
{
    /// <summary>How earlier links said that no fee is taken off.</summary>
    private const string SteamFeeField = "steam-fee";
    public const string StatTrakField = "stattrak";

    public const string RarityField = "rarity";
    public const string KindField = "kind";
    public const string StatTrakKind = "stattrak";
    public const string SouvenirKind = "souvenir";
    public const string NormalKind = "normal";

    /// <summary>Where the result is sold.</summary>
    public const string SaleField = "sell";

    private const int RowCount = TradeUpValidator.InputCount;
    private const int FloatDecimals = 6;
    private const string Enabled = "1";
    private const string Disabled = "0";

    /// <summary>Item, float, price and count.</summary>
    private const int CompactParts = 4;

    public override string ToolSlug => TradeUpCalculatorToolDescriptor.Slug;

    public IReadOnlyList<TradeUpRow> Rows { get; private set; } = [];

    /// <summary>Where the result is sold.</summary>
    public TradeUpSale Sale { get; private set; } = TradeUpSale.Steam;

    /// <summary>The places to choose from.</summary>
    public IReadOnlyList<TradeUpSale> Sales { get; private set; } = [];

    /// <summary>True when the contract gives a knife or gloves.</summary>
    public bool IsForKnife => Groups.Count > 0 && Groups[0].Row.Item!.RarityName == ITradeUpContractQuery.CovertRarityName;

    /// <summary>The best contracts for a better skin at confirmed prices, one per collection.</summary>
    public TradeUpContractList? BestContracts { get; private set; }

    /// <summary>The best contract for a knife or gloves from every case.</summary>
    public TradeUpContractList? KnifeContracts { get; private set; }

    /// <summary>The cheapest five skins that give a knife or gloves.</summary>
    public TradeUpListedContract? CheapestKnifeContract { get; private set; }

    /// <summary>True when the request carries no row at all; the page then opens with an example.</summary>
    public bool IsBlank { get; private set; }

    /// <summary>The different skins of the contract, in the order of their rows; empty while one of them is unknown or its float impossible.</summary>
    public IReadOnlyList<TradeUpGroup> Groups { get; private set; } = [];

    /// <summary>The skins that can be put in.</summary>
    public ToolStrip? Strip { get; private set; }

    /// <summary>The contract behind "Find me a good one"; null when no skin pays off.</summary>
    public string? SurpriseAddress { get; private set; }

    /// <summary>Opens the calculator with ten skins for a better one.</summary>
    public string AddressForSkin { get; private set; } = "?";

    /// <summary>Opens the calculator with five Covert skins.</summary>
    public string AddressForKnife { get; private set; } = "?";

    /// <summary>The colour of the page: that of the most valuable result.</summary>
    public int? Tint => pictureColour.GetHueStep(Outcomes.MaxBy(row => row.Outcome.PriceCents)?.ImageKey);

    public TradeUpResult? Result { get; private set; }

    public IReadOnlyList<TradeUpOutcomeRow> Outcomes { get; private set; } = [];

    public async Task<IActionResult> OnGetAsync(CancellationToken cancellationToken)
    {
        if (await PrepareToolPageAsync(cancellationToken) is { } notFound)
        {
            return notFound;
        }

        DescribePage();

        var isFormSubmission = Enumerable.Range(1, RowCount).Any(number => Request.Query.ContainsKey(TradeUpRow.FieldName(number, "variant")));
        Rows = Enumerable.Range(1, RowCount).Select(number => ReadRow(number, isFormSubmission)).ToList();
        Sales = TradeUpSale.GetAll(marketplaceFees);
        Sale = Request.Query[SteamFeeField] == Disabled ? TradeUpSale.WithoutFee : Sales.FirstOrDefault(sale => sale.Key == Request.Query[SaleField]) ?? TradeUpSale.Steam;
        IsBlank = !isFormSubmission && Rows.All(row => row.IsEmpty);
        if (IsBlank)
        {
            if (!await ShowExampleAsync(cancellationToken))
            {
                return NotFound();
            }

            await FindOffersAsync(cancellationToken);
            await ListContractsAsync(cancellationToken);
            await OfferSkinsAsync(cancellationToken);
            return Page();
        }

        Rows = CopyRowsDown(RepeatRows(Rows, isFormSubmission));

        var contract = await contractQuery.GetAsync(
            GameSlug,
            Rows.Select(row => row.Variant).Where(variant => variant.Length > 0).Distinct(StringComparer.Ordinal).ToList(),
            cancellationToken);
        if (contract is null)
        {
            return NotFound();
        }

        Rows = Cut(FindItems(Rows, contract));
        Calculate(contract);

        if (ModelState.IsValid && isFormSubmission)
        {
            return Redirect(Metadata.CanonicalPath + BuildAddress(Groups.Select(group => group.Compact), Sale));
        }

        await FindOffersAsync(cancellationToken);
        await ListContractsAsync(cancellationToken);
        await OfferSkinsAsync(cancellationToken);
        return Page();
    }

    /// <summary>Finds where each skin of the contract is cheapest, in the order of the comparison table: by what the buyer pays, never by who pays us.</summary>
    private async Task FindOffersAsync(CancellationToken cancellationToken)
    {
        var groups = new List<TradeUpGroup>();
        foreach (var group in Groups)
        {
            var item = group.Row.Item!;
            var comparison = await comparisonQuery.GetAsync(item.VariantIdentifier, cancellationToken);
            groups.Add(comparison?.Rows.FirstOrDefault(row => row.TotalBuyerPrice is not null) is { } cheapest
                ? group with { CheapestOffer = cheapest, BuyLink = linkBuilder.Build(cheapest.MarketplaceSlug, $"{GameSlug}/{item.ItemSlug}", item.VariantSlug, AffiliatePlacement.Tool) }
                : group);
        }

        Groups = groups;
    }

    public string? ErrorFor(string fieldName) =>
        ModelState.TryGetValue(fieldName, out var entry) && entry.Errors.Count > 0 ? entry.Errors[0].ErrorMessage : null;

    /// <summary>The contract with one more of a group, taken from the largest other one; null when there is no other.</summary>
    public string? AddressWithOneMore(TradeUpGroup group) =>
        Groups.Where(other => other != group).MaxBy(other => other.Count) is { } giver ? AddressAfterMove(giver, group, 1) : null;

    /// <summary>The contract with one less of a group, given to the first other one; null when there is no other.</summary>
    public string? AddressWithOneLess(TradeUpGroup group) =>
        Groups.FirstOrDefault(other => other != group) is { } taker ? AddressAfterMove(group, taker, 1) : null;

    /// <summary>The same contract with its result sold somewhere else.</summary>
    public string AddressWithSale(TradeUpSale sale) => BuildAddress(Groups.Select(group => group.Compact), sale);

    private string AddressAfterMove(TradeUpGroup giver, TradeUpGroup taker, int count) => BuildAddress(
        Groups
            .Select(group => group == giver ? group with { Count = group.Count - count } : group == taker ? group with { Count = group.Count + count } : group)
            .Where(group => group.Count > 0)
            .Select(group => group.Compact),
        Sale);

    /// <summary>
    /// Fills the strip: the skins of one rarity, the ones that return most when they fill the contract first.
    /// The search looks in every rarity, and also for what can come out: then it shows the skins that can become it.
    /// </summary>
    private async Task OfferSkinsAsync(CancellationToken cancellationToken)
    {
        var settings = options.Value;
        var current = Groups.Count > 0 ? Groups[0].Row.Item : null;
        var rarities = settings.Rarities.Select(name => (Name: name, Slug: SlugGenerator.Generate(name, nameof(settings.Rarities), 0).Value)).ToList();
        var asked = rarities.FirstOrDefault(rarity => rarity.Slug == Request.Query[RarityField]).Name
            ?? rarities.FirstOrDefault(rarity => rarity.Name == current?.RarityName).Name
            ?? rarities[^1].Name;
        var kind = Request.Query.ContainsKey(KindField)
            ? Request.Query[KindField].ToString() switch { StatTrakKind => TradeUpInputKind.StatTrak, SouvenirKind => TradeUpInputKind.Souvenir, _ => TradeUpInputKind.Normal }
            : current is { IsStatTrak: true } ? TradeUpInputKind.StatTrak : current is { IsSouvenir: true } ? TradeUpInputKind.Souvenir : TradeUpInputKind.Normal;
        var search = Request.Query[ToolStripSearch.FieldName].ToString().Trim();
        var isSearch = search.Length is > 1 and <= ToolStripSearch.MaximumLength;

        var words = search.Split([' ', '|', '-', '★'], StringSplitOptions.RemoveEmptyEntries);
        bool IsFound(string name) => Array.TrueForAll(words, word => name.Contains(word, StringComparison.OrdinalIgnoreCase));
        var offers = new List<(TradeUpOffer Offer, string? Detail)>();
        foreach (var rarity in rarities.Where(rarity => isSearch || rarity.Name == asked))
        {
            var list = await skinOffers.GetAsync(GameSlug, rarity.Name, kind, Sale, cancellationToken);
            foreach (var offer in list.Skins)
            {
                if (!isSearch || IsFound(offer.Skin.ItemName))
                {
                    offers.Add((offer, null));
                }
                else if (list.ResultsOf(offer) is var results && results.Count(result => IsFound(result.Name)) is > 0 and var count)
                {
                    offers.Add((offer, text["ChanceOf", formatter.FormatSharePercent(100m * count / results.Count), search].Value));
                }
            }
        }

        var shown = (isSearch
                ? offers.OrderBy(entry => entry.Detail is not null).ThenByDescending(entry => entry.Offer.IsConfirmed)
                : offers.Where(entry => entry.Offer.ReturnPercent <= settings.MaximumOfferedReturnPercent).OrderByDescending(entry => entry.Offer.IsConfirmed))
            .ThenByDescending(entry => entry.Offer.ReturnPercent)
            .Take(settings.OfferedSkins)
            .Select(entry => new ToolStripItem(
                entry.Offer.Skin.ItemSlug,
                entry.Offer.Skin.ItemName,
                entry.Detail is null ? AddressWith(entry.Offer) : AddressFullOf(entry.Offer),
                entry.Offer.Skin.ImageSourceUrl,
                formatter.FormatPrice(entry.Offer.Skin.ReferencePrice!.Amount),
                Groups.Any(group => group.IsSameSkin(entry.Offer.Skin)),
                entry.Detail))
            .ToList();

        var contract = Groups.Select((group, index) => new KeyValuePair<string, string>(TradeUpRow.CompactName(index + 1), group.Compact)).ToList();
        if (Sale != TradeUpSale.Steam)
        {
            contract.Add(new(SaleField, Sale.Key));
        }

        string StripAddress(string raritySlug, TradeUpInputKind askedKind) => QueryHelpers.AddQueryString(
            string.Empty,
            [.. contract.Where(field => field.Key != KindField).Select(field => KeyValuePair.Create(field.Key, (string?)field.Value)), new(RarityField, raritySlug), new(KindField, FieldOf(askedKind))]);

        SurpriseAddress = await FindSurpriseAsync(cancellationToken);
        var askedSlug = rarities.First(rarity => rarity.Name == asked).Slug;
        contract.Add(new(KindField, FieldOf(kind)));
        ChoiceItem KindChoice(string key, TradeUpInputKind choice) =>
            new(text[key].Value, StripAddress(askedSlug, kind == choice ? TradeUpInputKind.Normal : choice), kind == choice, "nofollow");
        // The knives stand first: on a phone the row begins with them.
        Strip = new ToolStrip(
            text["StripLabel"].Value,
            shown,
            [
                .. rarities.AsEnumerable().Reverse().Select(rarity => new ChoiceItem(text["Rarity", rarity.Name.Replace(" Grade", string.Empty, StringComparison.Ordinal)].Value, StripAddress(rarity.Slug, kind), !isSearch && rarity.Name == asked, "nofollow")),
            ],
            new ToolStripSearch(text["SearchLabel"].Value, search, contract),
            $"{askedSlug}:{kind}:{search}",
            [KindChoice("StatTrak", TradeUpInputKind.StatTrak), KindChoice("Souvenir", TradeUpInputKind.Souvenir)]);
    }

    /// <summary>
    /// The contract after a tap on a skin: full of it when the contract is still our example or of another kind, otherwise one more
    /// of it in the place of the most frequent other skin.
    /// </summary>
    private string AddressWith(TradeUpOffer offer)
    {
        var first = Groups.Count > 0 ? Groups[0].Row.Item : null;
        if (IsBlank || first is null || first.RarityRank != offer.Skin.RarityRank || first.IsStatTrak != offer.Skin.IsStatTrak)
        {
            return AddressFullOf(offer);
        }

        if (Groups.FirstOrDefault(group => group.IsSameSkin(offer.Skin)) is { } present)
        {
            return AddressWithOneMore(present) ?? AddressWithSale(Sale);
        }

        var giver = Groups.MaxBy(group => group.Count)!;
        return BuildAddress(
            [.. Groups.Select(group => group == giver ? group with { Count = group.Count - 1 } : group).Where(group => group.Count > 0).Select(group => group.Compact), offer.Compact + ":1"],
            Sale);
    }

    private string AddressFullOf(TradeUpOffer offer) => BuildAddress([FullOf(offer)], Sale);

    private static string FullOf(TradeUpOffer offer) => string.Create(CultureInfo.InvariantCulture, $"{offer.Compact}:{offer.InputCount}");

    private static string FieldOf(TradeUpInputKind kind) => kind switch
    {
        TradeUpInputKind.StatTrak => StatTrakKind,
        TradeUpInputKind.Souvenir => SouvenirKind,
        _ => NormalKind,
    };

    /// <summary>
    /// Fills the page with a contract that pays off at confirmed prices, or with the first configured example that has a price for
    /// everything when there is none. An example never shows a gain that rests on an unconfirmed price. False when the game is unknown.
    /// </summary>
    private async Task<bool> ShowExampleAsync(CancellationToken cancellationToken)
    {
        var emptyRows = Rows;
        List<TradeUpRow> mix = await GetGoodMixesAsync(cancellationToken) is [var good, ..] ? RowsOf(good) : [];
        if (mix.Count > 0 && await contractQuery.GetAsync(GameSlug, [.. mix.Select(row => row.Variant).Distinct(StringComparer.Ordinal)], cancellationToken) is { } mixContract)
        {
            Rows = FindItems([.. mix.Zip(emptyRows).Select(pair => pair.First with { Number = pair.Second.Number })], mixContract);
            Calculate(mixContract);
            if (Result is { UnpricedOutcomeCount: 0 })
            {
                return true;
            }

            ClearResult(emptyRows);
        }

        var examples = options.Value.Examples;
        var contract = await contractQuery.GetAsync(GameSlug, examples.Select(example => example.Name).ToList(), cancellationToken);
        if (contract is null)
        {
            return false;
        }

        foreach (var example in examples)
        {
            Rows = Cut(FindItems([.. emptyRows.Select(row => row with { Variant = example.Name, FloatText = example.FloatValue })], contract));
            Calculate(contract);
            if (Result is { UnpricedOutcomeCount: 0 } result && (result.ProfitCents <= 0 || IsConfirmed(result, contract)))
            {
                return true;
            }

            ClearResult(emptyRows);
        }

        return true;
    }

    private void ClearResult(IReadOnlyList<TradeUpRow> rows)
    {
        ModelState.Clear();
        (Result, Outcomes, Groups, Rows) = (null, [], [], rows);
    }

    private bool IsConfirmed(TradeUpResult result, TradeUpContractReadModel contract)
    {
        var check = skinOffers.PriceCheck();
        return Rows.All(row => check.IsConfirmed(row.Item!.ReferencePrice, row.Item.Evidence)) && check.IsConfirmed(result, contract.Candidates, Rows[0].Item!.IsStatTrak);
    }

    private static List<TradeUpRow> RowsOf(TradeUpMix mix) =>
        [.. mix.Parts.SelectMany(part => Enumerable.Repeat(
            new TradeUpRow(0, $"{part.Offer.Skin.ItemSlug}.{part.Offer.Skin.VariantSlug}", part.Offer.FloatValue.ToString("0.0##", CultureInfo.InvariantCulture)),
            part.Count))];

    /// <summary>The next good contract after the shown one, for the button that surprises; null when there is none.</summary>
    private async Task<string?> FindSurpriseAsync(CancellationToken cancellationToken)
    {
        if (IsForKnife && KnifeContracts is { Contracts: { Count: > 0 } knives })
        {
            var current = knives.ToList().FindIndex(contract => Groups[0].IsSameSkin(contract.Offer.Skin));
            return knives[(current + 1) % knives.Count].Url;
        }

        var mixes = await GetGoodMixesAsync(cancellationToken);
        var shown = Groups.Count > 0 ? mixes.ToList().FindIndex(mix => Groups[0].IsSameSkin(mix.Parts[0].Offer.Skin)) : -1;
        if (mixes.Count == 0 || (mixes.Count == 1 && shown == 0))
        {
            return null;
        }

        return BuildAddress(mixes[(shown + 1) % mixes.Count].Compact, Sale);
    }

    /// <summary>The contracts below the calculator: they are the reason to come back tomorrow, and each opens in the calculator.</summary>
    private async Task ListContractsAsync(CancellationToken cancellationToken)
    {
        var settings = options.Value;
        var best = new List<TradeUpListedContract>();
        foreach (var rarity in settings.Rarities)
        {
            var list = await skinOffers.GetAsync(GameSlug, rarity, TradeUpInputKind.Normal, Sale, cancellationToken);
            var priced = list.Skins.Where(offer => offer is { ReturnPercent: { } returned, ExpectedValueCents: not null, Best: not null }
                // A gain needs prices that several marketplaces confirm. A loss does not: nobody is tempted by it.
                && (offer.IsConfirmed || (returned <= 0m && rarity == ITradeUpContractQuery.CovertRarityName))
                && list.ResultsOf(offer).Count > 0);
            var contracts = priced
                .Where(offer => offer.ReturnPercent <= settings.MaximumOfferedReturnPercent)
                .OrderByDescending(offer => offer.ReturnPercent)
                .DistinctBy(offer => offer.Skin.CollectionIdentifier)
                .Select(offer => new TradeUpListedContract(offer, list.ResultsOf(offer), AddressFullOf(offer)))
                .ToList();
            if (rarity == ITradeUpContractQuery.CovertRarityName)
            {
                KnifeContracts = new TradeUpContractList(contracts);
                CheapestKnifeContract = contracts.MinBy(contract => contract.Offer.CostCents);
            }
            else
            {
                best.AddRange(contracts.Where(contract => contract.Offer.ReturnPercent > 0m));
            }
        }

        if (await GetGoodMixesAsync(cancellationToken) is [var opening, ..])
        {
            AddressForSkin = BuildAddress(opening.Compact, Sale);
        }
        else if (best.Count > 0)
        {
            AddressForSkin = best[0].Url;
        }

        AddressForKnife = KnifeContracts is { Contracts: [var first, ..] } ? first.Url : AddressForSkin;
        BestContracts = new TradeUpContractList([.. best.OrderByDescending(contract => contract.Offer.ReturnPercent).Take(settings.ListedContracts)]);
    }

    private Task<IReadOnlyList<TradeUpMix>> GetGoodMixesAsync(CancellationToken cancellationToken) =>
        skinOffers.GetGoodMixesAsync(GameSlug, Sale, cancellationToken);

    /// <summary>The rows of the contract: only the first five when they are Covert.</summary>
    private static List<TradeUpRow> Cut(List<TradeUpRow> rows) =>
        rows[0].Item is { } first ? [.. rows.Take(TradeUpOffers.InputCountOf(first.RarityName))] : rows;

    /// <summary>A name without an exterior means the one its float falls in.</summary>
    private static List<TradeUpRow> FindItems(IReadOnlyList<TradeUpRow> rows, TradeUpContractReadModel contract) => rows
        .Select(row =>
        {
            var matches = contract.Inputs.Where(input => string.Equals(input.Reference, row.Variant, StringComparison.Ordinal)).ToList();
            var byFloat = matches.Count > 1 && ToolInputReader.TryReadFloat(row.FloatText, out var value) && ExteriorOf(value, matches[0]) is var exterior
                ? matches.Find(input => input.Exterior == exterior)
                : null;
            return row with
            {
                Item = byFloat ?? matches.FirstOrDefault(),
                IsKnown = matches.Count > 0 || contract.UnusableReferences.Contains(row.Variant, StringComparer.Ordinal),
            };
        })
        .ToList();

    private TradeUpRow ReadRow(int number, bool isFormSubmission)
    {
        if (isFormSubmission)
        {
            return new TradeUpRow(number, WithTrademark(Field("variant")), ShortenFloat(Field("float")), Field("price"));
        }

        var parts = Request.Query[TradeUpRow.CompactName(number)].ToString().Split(':', CompactParts);
        string Part(int index) => parts.Length > index ? parts[index].Trim() : string.Empty;
        return new TradeUpRow(number, WithTrademark(Part(0)), ShortenFloat(Part(1)), Part(2));

        string Field(string part) => Request.Query[TradeUpRow.FieldName(number, part)].ToString().Trim();
    }

    /// <summary>A row with a count stands for as many equal rows; a contract has ten rows, whatever the counts say.</summary>
    private List<TradeUpRow> RepeatRows(IReadOnlyList<TradeUpRow> rows, bool isFormSubmission)
    {
        var counts = rows
            .Select(row => isFormSubmission
                ? Request.Query[row.CountField].ToString()
                : Request.Query[TradeUpRow.CompactName(row.Number)].ToString().Split(':', CompactParts) is { Length: CompactParts } parts ? parts[^1] : string.Empty)
            .Select(count => int.TryParse(count, NumberStyles.None, CultureInfo.InvariantCulture, out var number) ? Math.Clamp(number, 1, RowCount) : (int?)null)
            .ToList();
        if (counts.TrueForAll(count => count is null))
        {
            return [.. rows];
        }

        var repeated = rows
            .Zip(counts)
            .Where(entry => !entry.First.IsEmpty)
            .SelectMany(entry => Enumerable.Repeat(entry.First, entry.Second ?? 1))
            .Take(RowCount)
            .Select((row, index) => row with { Number = index + 1 })
            .ToList();
        repeated.AddRange(Enumerable.Range(repeated.Count + 1, RowCount - repeated.Count).Select(number => new TradeUpRow(number, string.Empty, string.Empty)));
        return repeated;
    }

    /// <summary>The sign in "StatTrak™ AK-47 | Redline" is hard to type.</summary>
    private static string WithTrademark(string name) => name.Replace("StatTrak ", "StatTrak™ ", StringComparison.OrdinalIgnoreCase);

    /// <summary>Marketplaces show floats with up to 18 decimals; the digits after the sixth never change an exterior.</summary>
    private static string ShortenFloat(string value)
    {
        var separator = value.IndexOfAny(['.', ',']);
        return separator >= 0 && value.Length > separator + 1 + FloatDecimals && value[(separator + 1)..].All(char.IsAsciiDigit)
            ? value[..(separator + 1 + FloatDecimals)]
            : value;
    }

    /// <summary>A row without an item takes the item of the row above, and its float where that is empty too.</summary>
    private static List<TradeUpRow> CopyRowsDown(IReadOnlyList<TradeUpRow> rows)
    {
        var filled = new List<TradeUpRow>();
        foreach (var row in rows)
        {
            filled.Add(row.Variant.Length == 0 && filled.Count > 0
                ? row with { Variant = filled[^1].Variant, FloatText = row.FloatText.Length > 0 ? row.FloatText : filled[^1].FloatText, PriceText = row.PriceText.Length > 0 ? row.PriceText : filled[^1].PriceText }
                : row);
        }

        return filled;
    }

    private void Calculate(TradeUpContractReadModel contract)
    {
        if (Rows.Any(row => row.IsEmpty))
        {
            ModelState.AddModelError(Rows.First(row => row.IsEmpty).VariantField, text["FillAllRows"].Value);
        }

        // A row equal to the one above it has the same problem, which is named once.
        var inputs = new List<TradeUpInput?>();
        TradeUpRow? previous = null;
        foreach (var row in Rows.Where(row => !row.IsEmpty))
        {
            inputs.Add(previous is not null && previous with { Number = row.Number } == row ? inputs[^1] : ReadInput(row));
            previous = row;
        }

        // The skins stay on the page with their sliders when one of them has no price.
        if (Rows.All(HasSlider))
        {
            Groups = Rows
                .GroupBy(row => (row.Item!.ItemSlug, row.Item.VariantSlug, row.FloatText, row.OwnPriceCents))
                .Select((group, index) => new TradeUpGroup(group.First() with { Number = index + 1 }, group.Count()))
                .ToList();
        }

        if (!ModelState.IsValid)
        {
            return;
        }

        var tradeUpInputs = inputs.Select(input => input!).ToList();
        var isStatTrak = tradeUpInputs[0].IsStatTrak;
        var candidates = ToCandidates(contract, isStatTrak);
        var tradeUpOptions = Sale.ToOptions(TradeUpOffers.InputCountOf(Rows[0].Item!.RarityName), options.Value, steamMarketFeeOptions.Value);

        var errors = TradeUpValidator.Validate(tradeUpInputs, candidates, tradeUpOptions);
        foreach (var error in errors)
        {
            // Skins of two rarities make a contract of the wrong size as well; the first message says what to do.
            if (error == errors[0])
            {
                AddContractError(error, tradeUpInputs, candidates);
            }
        }

        var statTrakText = Request.Query[StatTrakField].ToString();
        if (statTrakText.Length > 0 && ModelState.IsValid && (statTrakText == Enabled) != isStatTrak)
        {
            ModelState.AddModelError(Rows[0].VariantField, text["MixedStatTrak"].Value);
        }

        if (!ModelState.IsValid)
        {
            return;
        }

        Result = ContractCalculator.Calculate(tradeUpInputs, candidates, tradeUpOptions);
        var firstInputs = Groups.Select((_, index) => tradeUpInputs[Groups.Take(index).Sum(group => group.Count)]).ToList();
        Groups = [.. Groups.Select((group, index) => group with
        {
            HighestFloat = ContractCalculator.HighestFloatWithSameOutcomes(firstInputs[index], tradeUpInputs, candidates, tradeUpOptions),
        })];
        Outcomes = Result.Outcomes
            .Select(outcome =>
            {
                var candidate = contract.Candidates.Single(entry =>
                    string.Equals(entry.ItemSlug, outcome.ItemKey, StringComparison.Ordinal)
                    && string.Equals(CollectionKey(entry.CollectionIdentifier), outcome.CollectionKey, StringComparison.Ordinal));
                return new TradeUpOutcomeRow(outcome, candidate.ImageSourceUrl);
            })
            .ToList();
    }

    private static bool HasSlider(TradeUpRow row) =>
        row.Item is { } item
        && ToolInputReader.TryReadFloat(row.FloatText, out var value)
        && FloatRangeCalculator.IsWithinRange(value, item.MinimumFloat, item.MaximumFloat);

    /// <summary>The calculator input of a filled row, or <c>null</c> after recording what is wrong with it.</summary>
    private TradeUpInput? ReadInput(TradeUpRow row)
    {
        var item = row.Item;
        if (item is null)
        {
            AddRowError(row.VariantField, row.Variant.Length == 0 ? "ItemMissing" : row.IsKnown ? "ItemUnusable" : "ItemUnknown", row.Number);
        }

        if (!ToolInputReader.TryReadFloat(row.FloatText, out var floatValue))
        {
            AddRowError(row.FloatField, "FloatInvalid", row.Number);
            return null;
        }

        if (item is null)
        {
            return null;
        }

        if (!FloatRangeCalculator.IsWithinRange(floatValue, item.MinimumFloat, item.MaximumFloat))
        {
            AddRowError(
                row.FloatField,
                "FloatOutsideRange",
                row.Number,
                formatter.FormatFloatValue(item.MinimumFloat),
                formatter.FormatFloatValue(item.MaximumFloat));
            return null;
        }

        if (ExteriorOf(floatValue, item) is var exterior && exterior != item.Exterior)
        {
            // The reference price belongs to the exterior of the item, so it would be the wrong price for this float.
            AddRowError(row.FloatField, "ExteriorMismatch", row.Number, ExteriorFloatBands.GetLabel(exterior), ExteriorFloatBands.GetLabel(item.Exterior));
            return null;
        }

        if ((row.OwnPriceCents ?? ToCents(item.ReferencePrice)) is not { } priceCents)
        {
            AddRowError(row.VariantField, "PriceMissing", row.Number);
            return null;
        }

        return ToInput(item, floatValue, priceCents);
    }

    /// <summary>The exterior of a float of an item. The highest float of a skin can be where the next exterior begins, which the skin does not have.</summary>
    private static Exterior ExteriorOf(decimal floatValue, TradeUpContractInputReadModel item) =>
        floatValue == item.MaximumFloat
            ? (Exterior)(int)FloatRangeCalculator.GetIntervals(item.MinimumFloat, item.MaximumFloat)[^1].WearBand
            : ExteriorFloatBands.FromFloat(floatValue);

    internal static TradeUpInput ToInput(TradeUpContractInputReadModel item, decimal floatValue, long priceCents) =>
        new(
            $"{item.ItemSlug}.{item.VariantSlug}",
            CollectionKey(item.CollectionIdentifier),
            item.RarityRank,
            item.IsStatTrak,
            item.IsSouvenir,
            floatValue,
            item.MinimumFloat,
            item.MaximumFloat,
            priceCents);

    private void AddContractError(
        TradeUpValidationError error,
        List<TradeUpInput> inputs,
        List<TradeUpOutcomeCandidate> candidates)
    {
        // The message stands beside the first row that breaks the rule.
        var index = error switch
        {
            TradeUpValidationError.MixedRarity => inputs.FindIndex(input => input.RarityRank != inputs[0].RarityRank),
            TradeUpValidationError.MixedStatTrak => inputs.FindIndex(input => input.IsStatTrak != inputs[0].IsStatTrak),
            TradeUpValidationError.NoOutcomes => inputs.FindIndex(input =>
                !candidates.Exists(candidate => string.Equals(candidate.CollectionKey, input.CollectionKey, StringComparison.Ordinal))),
            _ => 0,
        };
        var row = Rows[Math.Max(index, 0)];
        ModelState.AddModelError(row.VariantField, text[error == TradeUpValidationError.NoOutcomes && row.Item!.RarityName == ITradeUpContractQuery.CovertRarityName ? "NoKnives" : error.ToString(), row.Item!.CollectionName].Value);
    }

    private void AddRowError(string fieldName, string resourceKey, params object[] arguments) =>
        ModelState.AddModelError(fieldName, text[resourceKey, arguments].Value);

    internal static List<TradeUpOutcomeCandidate> ToCandidates(TradeUpContractReadModel contract, bool isStatTrak) =>
        contract.Candidates
            // Gloves do not exist as StatTrak, so they cannot come out of a StatTrak contract.
            .Where(candidate => candidate.Variants.Any(variant => variant.IsStatTrak == isStatTrak))
            .Select(candidate => ToCandidate(candidate, isStatTrak))
            .ToList();

    private static TradeUpOutcomeCandidate ToCandidate(TradeUpContractCandidateReadModel candidate, bool isStatTrak) =>
        new(
            candidate.ItemSlug,
            candidate.ItemName,
            CollectionKey(candidate.CollectionIdentifier),
            candidate.MinimumFloat,
            candidate.MaximumFloat,
            candidate.Variants
                .Where(variant => variant.IsStatTrak == isStatTrak && variant.Exterior is not null)
                .GroupBy(variant => (WearBand)variant.Exterior!.Value)
                .ToDictionary(group => group.Key, group => ToCents(group.First().ReferencePrice)))
        {
            HasNoExterior = candidate.Variants.All(variant => variant.Exterior is null),
            ReferencePriceCentsWithoutExterior = ToCents(candidate.Variants.FirstOrDefault(variant => variant.IsStatTrak == isStatTrak && variant.Exterior is null)?.ReferencePrice),
        };

    internal static string CollectionKey(int collectionIdentifier) => collectionIdentifier.ToString(CultureInfo.InvariantCulture);

    /// <summary>The price in whole cents, or <c>null</c> when there is none or it is below one cent.</summary>
    internal static long? ToCents(PriceReadModel? price) =>
        price is { Amount: > 0m } && CentRounding.RoundHalfUp(price.Amount * 100m) is >= MoneyAmountParser.MinimumCents and var cents ? cents : null;

    /// <summary>Only slugs, prices, digits and separators reach this point, so nothing needs escaping.</summary>
    private static string BuildAddress(IEnumerable<string> groups, TradeUpSale sale) =>
        "?" + string.Join('&', groups.Select((group, index) => $"{TradeUpRow.CompactName(index + 1)}={group}")) + (sale == TradeUpSale.Steam ? string.Empty : $"&{SaleField}={sale.Key}");
}
