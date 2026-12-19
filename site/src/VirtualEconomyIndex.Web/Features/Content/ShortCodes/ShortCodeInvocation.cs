namespace VirtualEconomyIndex.Web.Features.Content.ShortCodes;

/// <summary>
/// One data short code found in a Markdown body (<c>content/README.md</c> section 4): the text between <c>{{</c> and
/// <c>}}</c> split on <c>:</c>, the first part being the name. <see cref="IsBlock"/> is true when the code is the only
/// text on its line.
/// </summary>
public sealed record ShortCodeInvocation(string Name, IReadOnlyList<string> Arguments, bool IsBlock)
{
    /// <summary>The code as an author writes it, for example <c>{{price:ak-47-redline}}</c>.</summary>
    public string ToCodeText() =>
        "{{" + string.Join(ShortCodeScanner.ArgumentSeparator, Arguments.Prepend(Name)) + "}}";
}
