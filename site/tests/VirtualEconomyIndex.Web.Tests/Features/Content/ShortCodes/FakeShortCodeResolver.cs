using VirtualEconomyIndex.Web.Features.Content.ShortCodes;

namespace VirtualEconomyIndex.Web.Tests.Features.Content.ShortCodes;

/// <summary>A resolver for one code name that returns what the test gives it, or throws.</summary>
internal sealed class FakeShortCodeResolver(string name, Func<ShortCodeInvocation, ShortCodeResult?> resolve) : IShortCodeResolver
{
    public List<ShortCodeInvocation> Resolved { get; } = [];

    public bool CanResolve(ShortCodeInvocation invocation) => invocation.Name == name;

    public ValueTask<ShortCodeResult?> ResolveAsync(ShortCodeInvocation invocation, ShortCodeContext context, CancellationToken cancellationToken)
    {
        Resolved.Add(invocation);
        return ValueTask.FromResult(resolve(invocation));
    }
}
