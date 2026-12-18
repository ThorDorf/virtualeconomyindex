namespace VirtualEconomyIndex.EndToEnd.Visual;

/// <summary>
/// The outcome of one comparison. <see cref="DifferenceImage"/> is a PNG the size of the larger image: differing pixels in
/// red, equal pixels as a faded copy of the baseline, and area covered by only one image in red.
/// </summary>
public sealed record ImageComparisonResult(
    bool Matches,
    bool SizesDiffer,
    long DifferentPixelCount,
    long PixelCount,
    string Description,
    byte[] DifferenceImage);
