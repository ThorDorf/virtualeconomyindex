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
}
