namespace VirtualEconomyIndex.Web.Components.SiteFooter;

/// <summary>One footer link column: its heading and its links.</summary>
public sealed record SiteFooterColumn(string Heading, IReadOnlyList<SiteFooterLink> Links);
