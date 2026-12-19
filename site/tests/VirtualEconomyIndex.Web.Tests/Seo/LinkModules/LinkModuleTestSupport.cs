using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Web.Seo.LinkModules;

namespace VirtualEconomyIndex.Web.Tests.Seo.LinkModules;

internal sealed class CapturingLinkLogger<T> : ILogger<T>
{
    public List<(LogLevel Level, string Message)> Entries { get; } = [];

    public IDisposable? BeginScope<TState>(TState state)
        where TState : notnull => null;

    public bool IsEnabled(LogLevel logLevel) => true;

    public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
    {
        Entries.Add((logLevel, formatter(state, exception)));
    }
}

internal static class LinkModuleTestSupport
{
    public static LinkModuleOptions Options() => new()
    {
        MinimumCandidates = 2,
        MaximumGlossaryLinksPerPage = 5,
        ForbiddenAnchorTexts = ["view", "click here", "more", "here"],
        Maximums = new Dictionary<string, int>(StringComparer.Ordinal) { ["Item:SameCollection"] = 3 },
    };

    public static IOptions<LinkModuleOptions> Wrap(LinkModuleOptions options) => Microsoft.Extensions.Options.Options.Create(options);

    public static LinkModuleBuilder Builder(LinkModuleOptions options, CapturingLinkLogger<LinkModuleBuilder>? logger = null)
    {
        IOptions<LinkModuleOptions> wrapped = Wrap(options);
        return new LinkModuleBuilder(wrapped, new AnchorTextRules(wrapped), logger ?? new CapturingLinkLogger<LinkModuleBuilder>());
    }
}
