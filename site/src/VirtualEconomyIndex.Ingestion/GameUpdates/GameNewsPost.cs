namespace VirtualEconomyIndex.Ingestion.GameUpdates;

/// <summary>One official news post of a game. Only the title and the link are kept; the body text is never stored.</summary>
/// <param name="SourceKey">The post identifier the source assigns (<c>gid</c>).</param>
/// <param name="Title">The post title as published.</param>
/// <param name="Url">The absolute link to the post.</param>
/// <param name="PublishedAtUtc">The publication time in Coordinated Universal Time.</param>
/// <param name="FeedName">The source's feed name, one of the configured official feed names.</param>
public sealed record GameNewsPost(string SourceKey, string Title, string Url, DateTime PublishedAtUtc, string FeedName);
