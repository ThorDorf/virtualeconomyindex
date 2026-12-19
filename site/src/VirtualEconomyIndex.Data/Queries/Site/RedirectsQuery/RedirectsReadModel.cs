using VirtualEconomyIndex.Domain.UrlRedirects;

namespace VirtualEconomyIndex.Data.Queries.Site;

/// <summary>
/// All redirect rules, keyed by <see cref="RedirectRule.FromPath"/> with an ordinal comparer, for
/// <c>RedirectResolver.Resolve</c>.
/// </summary>
public sealed record RedirectsReadModel(IReadOnlyDictionary<string, RedirectRule> RulesByFromPath);
