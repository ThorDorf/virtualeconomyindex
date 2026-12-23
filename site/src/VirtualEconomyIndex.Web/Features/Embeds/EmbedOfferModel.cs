namespace VirtualEconomyIndex.Web.Features.Embeds;

/// <summary>The section "Use this chart": the snippet to paste and the sentence to quote.</summary>
/// <param name="FramePath">The frame, to look at before using it.</param>
/// <param name="Snippet">The HTML to paste.</param>
/// <param name="Citation">The sentence to quote, or null where the page already prints one.</param>
public sealed record EmbedOfferModel(string FramePath, string Snippet, string? Citation);
