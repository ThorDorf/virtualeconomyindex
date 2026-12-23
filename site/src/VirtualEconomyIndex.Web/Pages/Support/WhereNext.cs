using VirtualEconomyIndex.Domain.Catalogue;

namespace VirtualEconomyIndex.Web.Pages.Support;

/// <summary>The addresses behind the partial <c>_WhereNext.cshtml</c>, which ends a page with somewhere to go; its texts are in <c>WhereNext.resx</c>.</summary>
public sealed class WhereNext
{
    public static string Path(WhereNextPlace place) => place switch
    {
        WhereNextPlace.Game => "/play/higher-or-lower/",
        WhereNextPlace.Movers => "/movers/",
        WhereNextPlace.Indexes => "/indexes/",
        WhereNextPlace.Marketplaces => "/marketplaces/",
        WhereNextPlace.Tools => "/tools/",
        _ => throw new ArgumentOutOfRangeException(nameof(place), place, "The place has no address."),
    };

    /// <summary>Our own drawing on the card of the place.</summary>
    public static string ImageKey(WhereNextPlace place) => ItemDrawing.Prefix + place switch
    {
        WhereNextPlace.Game => "crown-yellow",
        WhereNextPlace.Movers => "feather-orange",
        WhereNextPlace.Indexes => "gear-blue",
        WhereNextPlace.Marketplaces => "coins-green",
        WhereNextPlace.Tools => "gem-violet",
        _ => throw new ArgumentOutOfRangeException(nameof(place), place, "The place has no drawing."),
    };
}
