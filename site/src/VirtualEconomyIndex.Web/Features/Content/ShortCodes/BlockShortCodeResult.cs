namespace VirtualEconomyIndex.Web.Features.Content.ShortCodes;

/// <summary>A partial view rendered in place of a block code that stands alone on its line.</summary>
public sealed record BlockShortCodeResult(string PartialPath, object Model) : ShortCodeResult;
