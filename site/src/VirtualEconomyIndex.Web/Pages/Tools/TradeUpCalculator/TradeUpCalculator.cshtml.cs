using System.Globalization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.OutputCaching;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Queries;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Domain.Calculators.FloatRange;
using VirtualEconomyIndex.Domain.Calculators.Shared;
using VirtualEconomyIndex.Domain.Calculators.TradeUpContract;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Domain.Slugs;
using VirtualEconomyIndex.Web.Components.ChoiceControl;
using VirtualEconomyIndex.Web.Components.Formatting;
using VirtualEconomyIndex.Web.Features.Images;
using VirtualEconomyIndex.Web.Pages.Tools.Shared;
using VirtualEconomyIndex.Web.Seo;
using ContractCalculator = VirtualEconomyIndex.Domain.Calculators.TradeUpContract.TradeUpCalculator;

namespace VirtualEconomyIndex.Web.Pages.Tools.TradeUpCalculator;

/// <summary>
/// <c>/{gameSlug}/tools/trade-up-calculator/</c> (task TLS-018). The form sends three fields per row; a contract without
/// errors is answered with a redirect to the compact form <c>i1={item}.{variant}:{float}:{price}:{count}</c>, which is the link
/// people share. An empty price means the reference price at the time the link is opened. A link without counts has one row per skin.
/// </summary>
[OutputCache(PolicyName = OutputCachePolicyNames.Tool)]
public sealed class TradeUpCalculatorModel(
    ToolPageContext context,
    ITradeUpContractQuery contractQuery,
    TradeUpOffers skinOffers,
    IStringLocalizer<TradeUpCalculatorModel> text,
    IDisplayFormatter formatter,
    IOptions<TradeUpCalculatorOptions> options,
    IOptions<SteamMarketFeeOptions> steamMarketFeeOptions,
    IItemPictureColour pictureColour) : ToolPageModel(context)
{
    public const string SteamFeeField = "steam-fee";
    public const string StatTrakField = "stattrak";

    public const string RarityField = "rarity";
    public const string KindField = "kind";
    public const string StatTrakKind = "stattrak";

    private const int RowCount = TradeUpValidator.RequiredInputCount;
    private const int FloatDecimals = 6;
    private const string Enabled = "1";
    private const string Disabled = "0";

    /// <summary>Item, float, price and count.</summary>
    private const int CompactParts = 4;

    public override string ToolSlug => TradeUpCalculatorToolDescriptor.Slug;

    public IReadOnlyList<TradeUpRow> Rows { get; private set; } = [];

    public bool IsSteamFeeApplied { get; private set; }

    /// <summary>True when the request carries no row at all; the page then opens with an example.</summary>
    public bool IsBlank { get; private set; }

    /// <summary>The different skins of the contract, in the order of their rows; empty without a result.</summary>
    public IReadOnlyList<TradeUpGroup> Groups { get; private set; } = [];

    /// <summary>The skins that can be put in.</summary>
    public ToolStrip? Strip { get; private set; }

    /// <summary>The contract behind "Find me a good one"; null when no skin pays off.</summary>
    public string? SurpriseAddress { get; private set; }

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
        IsSteamFeeApplied = Request.Query[SteamFeeField] != Disabled;
        IsBlank = !isFormSubmission && Rows.All(row => row.IsEmpty);
        if (IsBlank)
        {
            if (!await ShowExampleAsync(cancellationToken))
            {
                return NotFound();
            }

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

        Rows = FindItems(Rows, contract);
        Calculate(contract);

        if (ModelState.IsValid && isFormSubmission)
        {
            return Redirect(Metadata.CanonicalPath + BuildAddress(Groups.Select(group => group.Compact), IsSteamFeeApplied));
        }

        await OfferSkinsAsync(cancellationToken);
        return Page();
    }

    public string? ErrorFor(string fieldName) =>
        ModelState.TryGetValue(fieldName, out var entry) && entry.Errors.Count > 0 ? entry.Errors[0].ErrorMessage : null;

    /// <summary>The contract with one more of a group, taken from the largest other one; null when there is no other.</summary>
    public string? AddressWithOneMore(TradeUpGroup group) =>
        Groups.Where(other => other != group).MaxBy(other => other.Count) is { } giver ? AddressAfterMove(giver, group, 1) : null;

    /// <summary>The contract with one less of a group, given to the first other one; null when there is no other.</summary>
    public string? AddressWithOneLess(TradeUpGroup group) =>
        Groups.FirstOrDefault(other => other != group) is { } taker ? AddressAfterMove(group, taker, 1) : null;

    /// <summary>The same contract with or without the Steam Market fee on its results.</summary>
    public string AddressWithSteamFee(bool isApplied) => BuildAddress(Groups.Select(group => group.Compact), isApplied);

    private string AddressAfterMove(TradeUpGroup giver, TradeUpGroup taker, int count) => BuildAddress(
        Groups
            .Select(group => group == giver ? group with { Count = group.Count - count } : group == taker ? group with { Count = group.Count + count } : group)
            .Where(group => group.Count > 0)
            .Select(group => group.Compact),
        IsSteamFeeApplied);

    /// <summary>
    /// Fills the strip: the skins of one rarity, the ones that return most when ten of them go in first. The search looks in every rarity.
    /// </summary>
    private async Task OfferSkinsAsync(CancellationToken cancellationToken)
    {
        var settings = options.Value;
        var current = Groups.Count > 0 ? Groups[0].Row.Item : null;
        var rarities = settings.Rarities.Select(name => (Name: name, Slug: SlugGenerator.Generate(name, nameof(settings.Rarities), 0).Value)).ToList();
        var asked = rarities.FirstOrDefault(rarity => rarity.Slug == Request.Query[RarityField]).Name
            ?? rarities.FirstOrDefault(rarity => rarity.Name == current?.RarityName).Name
            ?? rarities[^1].Name;
        var isStatTrak = Request.Query.ContainsKey(KindField) ? Request.Query[KindField] == StatTrakKind : current?.IsStatTrak == true;
        var search = Request.Query[ToolStripSearch.FieldName].ToString().Trim();
        var isSearch = search.Length is > 1 and <= ToolStripSearch.MaximumLength;

        var offers = new List<TradeUpOffer>();
        foreach (var rarity in rarities.Where(rarity => isSearch || rarity.Name == asked))
        {
            offers.AddRange((await skinOffers.GetAsync(GameSlug, rarity.Name, isStatTrak, OptionsFor(int.MaxValue), cancellationToken)).Skins);
        }

        var words = search.Split([' ', '|', '-'], StringSplitOptions.RemoveEmptyEntries);
        var shown = (isSearch
                ? offers.Where(offer => Array.TrueForAll(words, word => offer.Skin.ItemName.Contains(word, StringComparison.OrdinalIgnoreCase)))
                : offers.Where(offer => offer.ReturnPercent <= settings.MaximumOfferedReturnPercent))
            .OrderByDescending(offer => offer.IsConfirmed)
            .ThenByDescending(offer => offer.ReturnPercent)
            .Take(settings.OfferedSkins)
            .Select(offer => new ToolStripItem(
                offer.Skin.ItemSlug,
                offer.Skin.ItemName,
                AddressWith(offer),
                offer.Skin.ImageSourceUrl,
                formatter.FormatPrice(offer.Skin.ReferencePrice!.Amount),
                Groups.Any(group => group.IsSameSkin(offer.Skin.ItemSlug) && group.Row.Item!.IsStatTrak == isStatTrak)))
            .ToList();

        var contract = Groups.Select((group, index) => new KeyValuePair<string, string>(TradeUpRow.CompactName(index + 1), group.Compact)).ToList();
        if (!IsSteamFeeApplied)
        {
            contract.Add(new(SteamFeeField, Disabled));
        }

        string StripAddress(string raritySlug, bool statTrak) => QueryHelpers.AddQueryString(
            string.Empty,
            [.. contract.Select(field => KeyValuePair.Create(field.Key, (string?)field.Value)), new(RarityField, raritySlug), new(KindField, statTrak ? StatTrakKind : "normal")]);

        SurpriseAddress = await FindSurpriseAsync(cancellationToken);
        var askedSlug = rarities.First(rarity => rarity.Name == asked).Slug;
        contract.Add(new(KindField, isStatTrak ? StatTrakKind : "normal"));
        Strip = new ToolStrip(
            text["StripLabel"].Value,
            shown,
            [
                .. rarities.Select(rarity => new ChoiceItem(text["Rarity", rarity.Name.Replace(" Grade", string.Empty, StringComparison.Ordinal)].Value, StripAddress(rarity.Slug, isStatTrak), !isSearch && rarity.Name == asked, "nofollow")),
                new ChoiceItem(text["StatTrak"].Value, StripAddress(askedSlug, !isStatTrak), isStatTrak, "nofollow"),
            ],
            new ToolStripSearch(text["SearchLabel"].Value, search, contract),
            $"{askedSlug}:{isStatTrak}:{search}");
    }

    /// <summary>
    /// The contract after a tap on a skin: ten of it when the contract is still our example or of another kind, otherwise one more
    /// of it in the place of the most frequent other skin.
    /// </summary>
    private string AddressWith(TradeUpOffer offer)
    {
        var first = Groups.Count > 0 ? Groups[0].Row.Item : null;
        var compact = offer.Compact;
        if (IsBlank || first is null || first.RarityRank != offer.Skin.RarityRank || first.IsStatTrak != offer.Skin.IsStatTrak)
        {
            return BuildAddress([compact + ":" + RowCount.ToString(CultureInfo.InvariantCulture)], IsSteamFeeApplied);
        }

        if (Groups.FirstOrDefault(group => group.IsSameSkin(offer.Skin.ItemSlug)) is { } present)
        {
            return AddressWithOneMore(present) ?? AddressWithSteamFee(IsSteamFeeApplied);
        }

        var giver = Groups.MaxBy(group => group.Count)!;
        return BuildAddress(
            [.. Groups.Select(group => group == giver ? group with { Count = group.Count - 1 } : group).Where(group => group.Count > 0).Select(group => group.Compact), compact + ":1"],
            IsSteamFeeApplied);
    }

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
            Rows = FindItems([.. emptyRows.Select(row => row with { Variant = example.Name, FloatText = example.FloatValue })], contract);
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
            new TradeUpRow(0, $"{part.Offer.Skin.ItemSlug}.{part.Offer.Skin.VariantSlug}", part.Offer.FloatValue.ToString("0.0##", CultureInfo.InvariantCulture), string.Empty),
            part.Count))];

    /// <summary>The next good contract after the shown one, for the button that surprises; null when there is none.</summary>
    private async Task<string?> FindSurpriseAsync(CancellationToken cancellationToken)
    {
        var mixes = await GetGoodMixesAsync(cancellationToken);
        if (mixes.Count == 0)
        {
            return null;
        }

        var shown = Groups.Count > 0 ? mixes.ToList().FindIndex(mix => Groups[0].IsSameSkin(mix.Parts[0].Offer.Skin.ItemSlug)) : -1;
        return BuildAddress(
            mixes[(shown + 1) % mixes.Count].Parts.Select(part => string.Create(CultureInfo.InvariantCulture, $"{part.Offer.Compact}:{part.Count}")),
            IsSteamFeeApplied);
    }

    /// <summary>The good contracts of the highest rarity that has any.</summary>
    private async Task<IReadOnlyList<TradeUpMix>> GetGoodMixesAsync(CancellationToken cancellationToken)
    {
        foreach (var rarity in options.Value.Rarities.Reverse())
        {
            if ((await skinOffers.GetAsync(GameSlug, rarity, isStatTrak: false, OptionsFor(int.MaxValue), cancellationToken)).GoodMixes is { Count: > 0 } mixes)
            {
                return mixes;
            }
        }

        return [];
    }

    /// <summary>A name without an exterior means the one its float falls in.</summary>
    private static List<TradeUpRow> FindItems(IReadOnlyList<TradeUpRow> rows, TradeUpContractReadModel contract) => rows
        .Select(row =>
        {
            var matches = contract.Inputs.Where(input => string.Equals(input.Reference, row.Variant, StringComparison.Ordinal)).ToList();
            var byFloat = matches.Count > 1 && ToolInputReader.TryReadFloat(row.FloatText, out var value) && ExteriorFloatBands.FromFloat(value) is var exterior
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
        repeated.AddRange(Enumerable.Range(repeated.Count + 1, RowCount - repeated.Count).Select(number => new TradeUpRow(number, string.Empty, string.Empty, string.Empty)));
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

    /// <summary>A row without an item takes the item of the row above, and its float and price where they are empty too.</summary>
    private static List<TradeUpRow> CopyRowsDown(IReadOnlyList<TradeUpRow> rows)
    {
        var filled = new List<TradeUpRow>();
        foreach (var row in rows)
        {
            filled.Add(row.Variant.Length == 0 && filled.Count > 0
                ? row with { Variant = filled[^1].Variant, FloatText = Or(row.FloatText, filled[^1].FloatText), Price = Or(row.Price, filled[^1].Price) }
                : row);
        }

        return filled;

        static string Or(string own, string above) => own.Length > 0 ? own : above;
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

        if (!ModelState.IsValid)
        {
            return;
        }

        var tradeUpInputs = inputs.Select(input => input!).ToList();
        var isStatTrak = tradeUpInputs[0].IsStatTrak;
        var candidates = ToCandidates(contract, isStatTrak);
        var tradeUpOptions = OptionsFor(
            Rows.FirstOrDefault(row => string.Equals(row.Item!.RarityName, options.Value.CovertRarityName, StringComparison.Ordinal))?.Item!.RarityRank ?? int.MaxValue);

        var errors = TradeUpValidator.Validate(tradeUpInputs, candidates, tradeUpOptions);
        foreach (var error in errors)
        {
            // A Covert input never has a tier above it, so the missing outcomes would only repeat that message.
            if (error != TradeUpValidationError.NoOutcomes || errors.Count == 1)
            {
                AddContractError(error, tradeUpInputs, candidates, tradeUpOptions);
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
        Groups = Rows
            .GroupBy(row => (row.Item!.ItemSlug, row.Item.VariantSlug, row.FloatText, row.Price))
            .Select((group, index) => new TradeUpGroup(group.First() with { Number = index + 1 }, group.Count()))
            .ToList();
        Outcomes = Result.Outcomes
            .Select(outcome =>
            {
                var candidate = contract.Candidates.Single(entry =>
                    string.Equals(entry.ItemSlug, outcome.ItemKey, StringComparison.Ordinal)
                    && string.Equals(CollectionKey(entry.CollectionIdentifier), outcome.CollectionKey, StringComparison.Ordinal));
                var price = candidate.Variants
                    .FirstOrDefault(variant => variant.IsStatTrak == isStatTrak && (WearBand)variant.Exterior == outcome.WearBand)?.ReferencePrice;
                return new TradeUpOutcomeRow(
                    outcome,
                    candidate.CollectionName,
                    outcome.PriceCents is null || price is null ? null : new DateTimeOffset(price.ObservedAtUtc),
                    candidate.ImageSourceUrl);
            })
            .ToList();
    }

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

        long priceCents;
        if (row.Price.Length > 0)
        {
            if (!ToolInputReader.TryReadMoney(row.Price, MoneyAmountParser.MinimumCents, out priceCents))
            {
                AddRowError(row.PriceField, "PriceInvalid", row.Number);
                return null;
            }
        }
        else if (ExteriorFloatBands.FromFloat(floatValue) is var exterior && exterior != item.Exterior)
        {
            // The reference price belongs to the exterior of the item, so it would be the wrong price for this float.
            AddRowError(row.FloatField, "ExteriorMismatch", row.Number, ExteriorFloatBands.GetLabel(exterior), ExteriorFloatBands.GetLabel(item.Exterior));
            return null;
        }
        else if (ToCents(item.ReferencePrice) is { } referencePriceCents)
        {
            priceCents = referencePriceCents;
        }
        else
        {
            AddRowError(row.PriceField, "PriceMissing", row.Number);
            return null;
        }

        return ToInput(item, floatValue, priceCents);
    }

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
        List<TradeUpOutcomeCandidate> candidates,
        TradeUpOptions tradeUpOptions)
    {
        // The message stands beside the first row that breaks the rule.
        var index = error switch
        {
            TradeUpValidationError.MixedRarity => inputs.FindIndex(input => input.RarityRank != inputs[0].RarityRank),
            TradeUpValidationError.MixedStatTrak => inputs.FindIndex(input => input.IsStatTrak != inputs[0].IsStatTrak),
            TradeUpValidationError.SouvenirNotAllowed => inputs.FindIndex(input => input.IsSouvenir),
            TradeUpValidationError.CovertNotSupported => inputs.FindIndex(input => input.RarityRank >= tradeUpOptions.CovertRarityRank),
            TradeUpValidationError.NoOutcomes => inputs.FindIndex(input =>
                !candidates.Exists(candidate => string.Equals(candidate.CollectionKey, input.CollectionKey, StringComparison.Ordinal))),
            _ => 0,
        };
        var row = Rows[Math.Max(index, 0)];
        ModelState.AddModelError(row.VariantField, text[error.ToString(), row.Item!.CollectionName].Value);
    }

    private void AddRowError(string fieldName, string resourceKey, params object[] arguments) =>
        ModelState.AddModelError(fieldName, text[resourceKey, arguments].Value);

    private TradeUpOptions OptionsFor(int covertRarityRank) =>
        new(covertRarityRank, options.Value.NormaliseInputFloats, IsSteamFeeApplied, steamMarketFeeOptions.Value.ToRates());

    internal static List<TradeUpOutcomeCandidate> ToCandidates(TradeUpContractReadModel contract, bool isStatTrak) =>
        contract.Candidates.Select(candidate => ToCandidate(candidate, isStatTrak)).ToList();

    private static TradeUpOutcomeCandidate ToCandidate(TradeUpContractCandidateReadModel candidate, bool isStatTrak) =>
        new(
            candidate.ItemSlug,
            candidate.ItemName,
            CollectionKey(candidate.CollectionIdentifier),
            candidate.MinimumFloat,
            candidate.MaximumFloat,
            candidate.Variants
                .Where(variant => variant.IsStatTrak == isStatTrak)
                .GroupBy(variant => (WearBand)variant.Exterior)
                .ToDictionary(group => group.Key, group => ToCents(group.First().ReferencePrice)));

    private static string CollectionKey(int collectionIdentifier) => collectionIdentifier.ToString(CultureInfo.InvariantCulture);

    /// <summary>The price in whole cents, or <c>null</c> when there is none or it is below one cent.</summary>
    internal static long? ToCents(PriceReadModel? price) =>
        price is { Amount: > 0m } && CentRounding.RoundHalfUp(price.Amount * 100m) is >= MoneyAmountParser.MinimumCents and var cents ? cents : null;

    /// <summary>Only slugs, digits and separators reach this point, so nothing needs escaping.</summary>
    private static string BuildAddress(IEnumerable<string> groups, bool isSteamFeeApplied) =>
        "?" + string.Join('&', groups.Select((group, index) => $"{TradeUpRow.CompactName(index + 1)}={group}")) + (isSteamFeeApplied ? string.Empty : $"&{SteamFeeField}={Disabled}");
}
