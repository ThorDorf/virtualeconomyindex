namespace VirtualEconomyIndex.Web.Pages.Home.Shell;

/// <summary>Something a visitor can do on this site, shown by a result of today.</summary>
/// <param name="Label">What it is, in a few words.</param>
/// <param name="Answer">The result, large.</param>
/// <param name="Detail">What the result is about.</param>
/// <param name="Path">Where the visitor does it.</param>
/// <param name="ImageKey">The picture of the item, or null.</param>
/// <param name="IsGain">Whether the result is money the visitor gains.</param>
public sealed record HomeOffer(string Label, string Answer, string Detail, string Path, string? ImageKey, bool IsGain);
