namespace VirtualEconomyIndex.Web.Features.Content.ShortCodes;

/// <summary>A block code resolved to a partial view and its model.</summary>
public sealed record PartialContentSegment(string PartialPath, object Model) : ContentSegment;
