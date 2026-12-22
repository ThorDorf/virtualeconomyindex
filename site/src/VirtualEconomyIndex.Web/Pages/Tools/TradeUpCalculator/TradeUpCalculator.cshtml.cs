using System.Globalization;
using System.Text;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.OutputCaching;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Queries;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Domain.Calculators.FloatRange;
using VirtualEconomyIndex.Domain.Calculators.Shared;
using VirtualEconomyIndex.Domain.Calculators.TradeUpContract;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Web.Components.Formatting;
using VirtualEconomyIndex.Web.Pages.Tools.Shared;
using VirtualEconomyIndex.Web.Seo;
using ContractCalculator = VirtualEconomyIndex.Domain.Calculators.TradeUpContract.TradeUpCalculator;

namespace VirtualEconomyIndex.Web.Pages.Tools.TradeUpCalculator;

/// <summary>
/// <c>/{gameSlug}/tools/trade-up-calculator/</c> (task TLS-018). The form sends three fields per row; a contract without
/// errors is answered with a redirect to the compact form <c>i1={item}.{variant}:{float}:{price}</c>, which is the link
/// people share. An empty price means the reference price at the time the link is opened.
/// </summary>
[OutputCache(PolicyName = OutputCachePolicyNames.Tool)]
public sealed class TradeUpCalculatorModel(
    ToolPageContext context,
    ITradeUpContractQuery contractQuery,
    IStringLocalizer<TradeUpCalculatorModel> text,
    IDisplayFormatter formatter,
    IOptions<TradeUpCalculatorOptions> options,
    IOptions<SteamMarketFeeOptions> steamMarketFeeOptions) : ToolPageModel(context)
{
    public const string SteamFeeField = "steam-fee";
    public const string FillRowsField = "fill-rows";
    public const string StatTrakField = "stattrak";

    /// <summary>The identifier of the result, the target of the redirect so that small screens open at the result.</summary>
    public const string ResultIdentifier = "trade-up-result";

    private const int RowCount = TradeUpValidator.RequiredInputCount;
    private const int FloatDecimals = 6;
    private const string Enabled = "1";

    public override string ToolSlug => TradeUpCalculatorToolDescriptor.Slug;

    public IReadOnlyList<TradeUpRow> Rows { get; private set; } = [];

    public bool IsSteamFeeApplied { get; private set; }

    public bool FillRows { get; private set; } = true;

    /// <summary>True when the request carries no row at all; the page then opens with an example.</summary>
    public bool IsBlank { get; private set; }

    /// <summary>True when the rows after the first need attention: they hold something of their own, or have a mistake.</summary>
    public bool ShowsMoreRows => !FillRows || Rows.Skip(1).Any(row =>
        !IsFilledFromAbove(row) || new[] { row.VariantField, row.FloatField, row.PriceField }.Any(name => ErrorFor(name) is not null));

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
        IsSteamFeeApplied = Request.Query[SteamFeeField] == Enabled;
        FillRows = !isFormSubmission || Request.Query[FillRowsField] == Enabled;
        IsBlank = !isFormSubmission && Rows.All(row => row.IsEmpty);
        if (IsBlank)
        {
            return await ShowExampleAsync(cancellationToken) ? Page() : NotFound();
        }

        if (FillRows)
        {
            Rows = CopyRowsDown(Rows);
        }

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

        return ModelState.IsValid && isFormSubmission ? Redirect(BuildCompactUrl()) : Page();
    }

    public string? ErrorFor(string fieldName) =>
        ModelState.TryGetValue(fieldName, out var entry) && entry.Errors.Count > 0 ? entry.Errors[0].ErrorMessage : null;

    /// <summary>
    /// True for a row that equals the one above it while empty rows are filled from above. The form shows it empty, so that a
    /// change to the row above still reaches it.
    /// </summary>
    public bool IsFilledFromAbove(TradeUpRow row)
    {
        ArgumentNullException.ThrowIfNull(row);
        return FillRows && row.Number > 1 && (row.IsEmpty || Rows[row.Number - 2] with { Number = row.Number } == row);
    }

    /// <summary>Fills the page with the first example that has a price for everything. False when the game is unknown.</summary>
    private async Task<bool> ShowExampleAsync(CancellationToken cancellationToken)
    {
        var examples = options.Value.Examples;
        var contract = await contractQuery.GetAsync(GameSlug, examples.Select(example => example.Name).ToList(), cancellationToken);
        if (contract is null)
        {
            return false;
        }

        var emptyRows = Rows;
        foreach (var example in examples)
        {
            Rows = FindItems([.. emptyRows.Select(row => row with { Variant = example.Name, FloatText = example.FloatValue })], contract);
            Calculate(contract);
            if (Result is { UnpricedOutcomeCount: 0 })
            {
                return true;
            }

            ModelState.Clear();
            (Result, Outcomes, Rows) = (null, [], emptyRows);
        }

        return true;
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
            return new TradeUpRow(number, Field("variant"), ShortenFloat(Field("float")), Field("price"));
        }

        var parts = Request.Query[TradeUpRow.CompactName(number)].ToString().Split(':', 3);
        string Part(int index) => parts.Length > index ? parts[index].Trim() : string.Empty;
        return new TradeUpRow(number, Part(0), ShortenFloat(Part(1)), Part(2));

        string Field(string part) => Request.Query[TradeUpRow.FieldName(number, part)].ToString().Trim();
    }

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
        var candidates = contract.Candidates.Select(candidate => ToCandidate(candidate, isStatTrak)).ToList();
        var settings = options.Value;
        var tradeUpOptions = new TradeUpOptions(
            Rows.FirstOrDefault(row => string.Equals(row.Item!.RarityName, settings.CovertRarityName, StringComparison.Ordinal))?.Item!.RarityRank ?? int.MaxValue,
            settings.NormaliseInputFloats,
            IsSteamFeeApplied,
            steamMarketFeeOptions.Value.ToRates());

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

        return new TradeUpInput(
            $"{item.ItemSlug}.{item.VariantSlug}",
            CollectionKey(item.CollectionIdentifier),
            item.RarityRank,
            item.IsStatTrak,
            item.IsSouvenir,
            floatValue,
            item.MinimumFloat,
            item.MaximumFloat,
            priceCents);
    }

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
    private static long? ToCents(PriceReadModel? price) =>
        price is { Amount: > 0m } && CentRounding.RoundHalfUp(price.Amount * 100m) is >= MoneyAmountParser.MinimumCents and var cents ? cents : null;

    private string BuildCompactUrl()
    {
        var url = new StringBuilder(Metadata.CanonicalPath).Append('?');
        foreach (var row in Rows)
        {
            // Only slugs, digits and separators reach this point, so nothing needs escaping.
            url.Append(TradeUpRow.CompactName(row.Number)).Append('=')
                .Append(row.Item!.ItemSlug).Append('.').Append(row.Item.VariantSlug)
                .Append(':').Append(row.FloatText.Replace(',', '.'))
                .Append(':').Append(row.Price.TrimStart('$').Replace(',', '.'))
                .Append('&');
        }

        url.Append(StatTrakField).Append('=').Append(Rows[0].Item!.IsStatTrak ? '1' : '0');
        if (IsSteamFeeApplied)
        {
            url.Append('&').Append(SteamFeeField).Append('=').Append('1');
        }

        return url.Append('#').Append(ResultIdentifier).ToString();
    }
}
