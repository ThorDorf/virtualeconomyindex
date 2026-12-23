namespace VirtualEconomyIndex.Web.Pages.Support;

/// <summary>The two coloured halves at the end of a page: the price game and a random item (<c>_PlayPair.cshtml</c>).</summary>
/// <param name="GamePictureKey">The picture beside the price game, or null.</param>
/// <param name="SurprisePictureKey">The picture beside the random item, or null.</param>
/// <param name="GameSlug">The game the random item comes from.</param>
public sealed record PlayPair(string? GamePictureKey, string? SurprisePictureKey, string GameSlug);
