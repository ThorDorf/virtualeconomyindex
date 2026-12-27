namespace VirtualEconomyIndex.Worker.Distribution.Dispatch;

/// <param name="Text">The text, without the link.</param>
/// <param name="TargetUrl">The page the post leads to.</param>
/// <param name="ImagePng">The picture.</param>
/// <param name="AlternativeText">What the picture says.</param>
/// <param name="ReplyText">What we answer below our own post, such as the end of a story; empty for none.</param>
/// <param name="LinkTitle">The words on the link.</param>
public sealed record ChannelPost(string Text, string TargetUrl, byte[] ImagePng, string AlternativeText, string ReplyText, string LinkTitle);
