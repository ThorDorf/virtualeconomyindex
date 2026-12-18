namespace VirtualEconomyIndex.Web.Seo.Normalisation;

/// <summary>The canonical form of a request URL. <see cref="QueryString"/> includes the leading <c>?</c>, or is empty.</summary>
public sealed record CanonicalUrl(string Path, string QueryString, bool Changed);
