namespace VirtualEconomyIndex.Web.Components.AdvertisingSlot;

/// <summary>One of the site's own features, shown in a slot.</summary>
/// <param name="Key">The name of the promotion, written to <c>data-house-promotion</c>.</param>
/// <param name="Heading">One short line.</param>
/// <param name="Text">One line under it.</param>
/// <param name="ActionText">The words of the link.</param>
/// <param name="ActionUrl">A path on this site.</param>
public sealed record HousePromotion(string Key, string Heading, string Text, string ActionText, string ActionUrl);
