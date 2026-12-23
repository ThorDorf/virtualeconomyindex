namespace VirtualEconomyIndex.Web.Pages.Updates.Update;

/// <summary>What the headline index did since the update: a sentence and the link to the index.</summary>
public sealed record IndexEffectText(string Before, string LinkText, string Url);
