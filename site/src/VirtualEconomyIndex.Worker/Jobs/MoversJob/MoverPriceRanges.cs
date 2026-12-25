namespace VirtualEconomyIndex.Worker.Jobs.MoversJob;

/// <summary>The lowest and highest price of a variant in a stretch of time; null without a price in it.</summary>
public sealed record MoverPriceRange(decimal Lowest, decimal Highest);

/// <summary>
/// The prices around both ends of every window. On a game's own exchange one careless trade sets the price for a while, so a
/// move counts only when the prices of the last hours and the prices around the start of the window do not overlap.
/// <c>TypicalBeforeDayStart</c> is the median daily close of the days before the 24 hour window, null without a close in them.
/// </summary>
public sealed record MoverPriceRanges(
    int VariantIdentifier,
    MoverPriceRange? Now,
    MoverPriceRange? Around24HoursAgo,
    MoverPriceRange? Around7DaysAgo,
    MoverPriceRange? Around30DaysAgo,
    decimal? TypicalBeforeDayStart = null);
