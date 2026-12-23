using System.ComponentModel;
using VirtualEconomyIndex.Web.Features.Content.FrontMatter;

namespace VirtualEconomyIndex.Web.Features.Content.Documents;

/// <summary>
/// What a link or a list needs of a content file: a <see cref="ContentDocument"/> without its body. The body of a text holds
/// live tables and prices, so building it costs many statements; for a list of all articles that took 14 seconds.
/// </summary>
[ImmutableObject(true)]
public sealed record ContentOutline(ContentFrontMatter FrontMatter, int WordCount, string UrlPath, DateTime ModifiedAtUtc);
