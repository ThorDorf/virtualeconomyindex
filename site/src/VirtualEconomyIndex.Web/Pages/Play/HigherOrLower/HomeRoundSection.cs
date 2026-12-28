using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Queries.Pricing;
using VirtualEconomyIndex.Web.Components.Formatting;
using VirtualEconomyIndex.Web.Pages.Home.Shell;
using VirtualEconomyIndex.Web.Pages.Support;

namespace VirtualEconomyIndex.Web.Pages.Play.HigherOrLower;

/// <summary>One of the two items a visitor of the home page chooses between.</summary>
/// <param name="Name">Its name.</param>
/// <param name="Kind">Its version or kind, or an empty text.</param>
/// <param name="ImageKey">Its picture.</param>
/// <param name="PriceText">Its price, shown after the choice.</param>
/// <param name="IsDearer">Whether it costs more than the other one.</param>
public sealed record HomeRoundSide(string Name, string Kind, string? ImageKey, string PriceText, bool IsDearer);

/// <summary>The first two items of today's round of "Higher or lower", and the page where the round goes on.</summary>
public sealed record HomeRound(HomeRoundSide First, HomeRoundSide Second, string GamePath);

/// <summary>"Which costs more?" on the home page: the first two items of today's round. It is answered without a script.</summary>
public sealed class HomeRoundSection(HigherOrLowerRoundReader rounds, IDisplayFormatter formatter, IOptions<HigherOrLowerOptions> options) : IPageSection<HomePageContext>
{
    /// <summary>Below the sales that pass by and above the games to play.</summary>
    public int Order => 575;

    public string PartialPath => "~/Pages/Play/HigherOrLower/_HomeRound.cshtml";

    public async ValueTask<object?> BuildModelAsync(HomePageContext context, CancellationToken cancellationToken) =>
        await rounds.ReadAsync(options.Value.GameSlug, null, null, cancellationToken) is { Items: [var first, var second, ..] } && first.ClosePrice != second.ClosePrice
            ? new HomeRound(Side(first, second), Side(second, first), HigherOrLowerPaths.Default)
            : null;

    private HomeRoundSide Side(HigherOrLowerItemReadModel item, HigherOrLowerItemReadModel other)
    {
        var name = HigherOrLowerItemName.Of(item);
        return new HomeRoundSide(name.Title, name.Kind, item.ImageSourceUrl, formatter.FormatPrice(item.ClosePrice), item.ClosePrice > other.ClosePrice);
    }
}
