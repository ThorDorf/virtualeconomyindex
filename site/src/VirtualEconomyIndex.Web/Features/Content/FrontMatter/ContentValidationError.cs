namespace VirtualEconomyIndex.Web.Features.Content.FrontMatter;

/// <summary>One broken rule: the rule, the front matter key (or <c>body</c>) it concerns and a message for the author.</summary>
public sealed record ContentValidationError(ContentValidationRule Rule, string Key, string Message);
