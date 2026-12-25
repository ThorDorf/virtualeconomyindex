namespace VirtualEconomyIndex.Worker.Distribution.Core;

/// <summary>One piece of news before it is split into one post per channel.</summary>
/// <param name="PostType">The type key, such as <c>TopMovers</c>.</param>
/// <param name="DeduplicationKey">The same news is planned once, whatever the number of channels.</param>
/// <param name="Text">Writes the text for a channel within the given length, without the link.</param>
/// <param name="TargetPath">The page the post leads to, with leading and trailing slash.</param>
/// <param name="ImagePng">The picture.</param>
/// <param name="AlternativeText">What the picture says, for readers who cannot see it.</param>
/// <param name="ReplyText">What we answer below our own post; empty for none.</param>
/// <param name="LinkTitle">The words on the link.</param>
public sealed record DistributionPostContent(
    string PostType,
    string DeduplicationKey,
    Func<int, string> Text,
    string TargetPath,
    byte[] ImagePng,
    string AlternativeText,
    string ReplyText,
    string LinkTitle);
