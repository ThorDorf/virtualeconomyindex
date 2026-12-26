using VirtualEconomyIndex.Web.Components.Breadcrumb;
using VirtualEconomyIndex.Web.Components.ChoiceControl;

namespace VirtualEconomyIndex.Web.Pages.Games.CurrencyExchange;

/// <summary>The model of <c>_CurrencyExchange.cshtml</c>: an amount of one currency of a game in any other.</summary>
/// <param name="Heading">The heading of the page.</param>
/// <param name="GameTag">The short name of the game.</param>
/// <param name="League">The league the prices are from.</param>
/// <param name="Unit">The plural of the currency the prices are in.</param>
/// <param name="Trail">The breadcrumb.</param>
/// <param name="Games">The same page of each game that has one.</param>
/// <param name="Path">The address of the page.</param>
/// <param name="WellKnown">The currencies every player knows, the most valuable first.</param>
/// <param name="Others">The others, by name.</param>
/// <param name="Known">The currency whose rate players ask for most.</param>
/// <param name="Given">The currency the visitor has.</param>
/// <param name="Wanted">The currency it is told in.</param>
/// <param name="Amount">How many of <paramref name="Given"/>.</param>
/// <param name="UpdatedAt">When the prices were last calculated.</param>
public sealed record CurrencyExchangeModel(
    string Heading,
    string GameTag,
    string League,
    string Unit,
    IReadOnlyList<BreadcrumbItem> Trail,
    IReadOnlyList<ChoiceItem> Games,
    string Path,
    IReadOnlyList<ExchangeCurrency> WellKnown,
    IReadOnlyList<ExchangeCurrency> Others,
    ExchangeCurrency Known,
    ExchangeCurrency Given,
    ExchangeCurrency Wanted,
    decimal Amount,
    DateTimeOffset UpdatedAt)
{
    private const int HueSteps = 12;

    public const string AmountField = "amount";

    public const string GivenField = "have";

    public const string WantedField = "want";

    /// <summary>What the visitor gets, as printed.</summary>
    public string Result => CurrencyExchangeBuilder.FormatAmount(Amount * Given.Price / Wanted.Price);

    /// <summary>The two grounds never have the same colour; the script does the same.</summary>
    public int? WantedTint => Wanted.Tint is { } tint && tint == Given.Tint ? (tint + (HueSteps / 2)) % HueSteps : Wanted.Tint;

    public string UrlOf(ExchangeCurrency given, ExchangeCurrency wanted) =>
        Path + QueryString.Create(GivenField, given.Name).Add(WantedField, wanted.Name).ToUriComponent();
}

/// <summary>One currency.</summary>
/// <param name="Name">Its name.</param>
/// <param name="Path">Its page, or null for the currency the prices are in.</param>
/// <param name="ImageKey">Its picture.</param>
/// <param name="Tint">The colour behind the picture.</param>
/// <param name="Price">Its price in the currency of the game.</param>
/// <param name="ChangePercent7Days">The change of that price in a week, or null when it is unknown.</param>
public sealed record ExchangeCurrency(string Name, string? Path, string? ImageKey, int? Tint, decimal Price, decimal? ChangePercent7Days = null);
