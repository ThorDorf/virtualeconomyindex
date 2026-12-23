namespace VirtualEconomyIndex.Data.Queries.Catalogue;

/// <summary>The steps of ten that divide the prices of a game.</summary>
public static class AllItemsPrice
{
    /// <summary>All prices below one share this step.</summary>
    public const int LowestMagnitude = -1;

    /// <summary>2 for a price from 100 up to 1,000, 3 from 1,000 up to 10,000, and so on.</summary>
    public static int? MagnitudeOf(decimal? price) => price switch
    {
        null => null,
        < 1m => LowestMagnitude,
        { } amount => (int)Math.Floor(Math.Log10((double)amount)),
    };
}
