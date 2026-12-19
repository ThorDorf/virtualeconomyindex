using VirtualEconomyIndex.Data.Queries.Site;
using VirtualEconomyIndex.Domain.UrlRedirects;

namespace VirtualEconomyIndex.Web.Tests.Seo.Redirects;

/// <summary>A redirects query that returns the configured rules, or throws when <see cref="Fails"/> is set.</summary>
internal sealed class FakeRedirectsQuery : IRedirectsQuery
{
    public Dictionary<string, RedirectRule> Rules { get; } = new(StringComparer.Ordinal);

    public bool Fails { get; set; }

    public int CallCount { get; private set; }

    public void AddMoved(string fromPath, string toPath) => Rules[fromPath] = new RedirectRule(fromPath, toPath, 301);

    public void AddGone(string fromPath) => Rules[fromPath] = new RedirectRule(fromPath, null, 410);

    public Task<RedirectsReadModel> GetAsync(CancellationToken cancellationToken)
    {
        CallCount++;
        if (Fails)
        {
            throw new InvalidOperationException("The database did not answer.");
        }

        return Task.FromResult(new RedirectsReadModel(new Dictionary<string, RedirectRule>(Rules, StringComparer.Ordinal)));
    }
}
