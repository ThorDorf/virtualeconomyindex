namespace VirtualEconomyIndex.Web.Pages.Items.Related;

/// <summary>The model of <c>_MethodologyLinks.cshtml</c>.</summary>
public sealed record MethodologyLinksModel(string Heading, IReadOnlyList<MethodologyLink> Links);

/// <summary>A link to one methodology page.</summary>
public sealed record MethodologyLink(string Title, string Path);
