namespace VirtualEconomyIndex.Worker.Distribution.Dispatch;

/// <param name="Text">The text, without the link.</param>
/// <param name="TargetUrl">The page the post leads to.</param>
/// <param name="ImagePng">The picture.</param>
/// <param name="AlternativeText">What the picture says.</param>
public sealed record ChannelPost(string Text, string TargetUrl, byte[] ImagePng, string AlternativeText);
