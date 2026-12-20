using VirtualEconomyIndex.Web.Features.Content.ShortCodes;

namespace VirtualEconomyIndex.Web.Pages.Glossary.Terms;

/// <summary>
/// The body of a glossary file split for <c>_GlossaryTermLayout</c>: the explanation (the page body), the example text and
/// the live example (the block short codes under the <c>Example</c> heading). <see cref="LiveExample"/> is <c>null</c> when
/// the example holds no block short code.
/// </summary>
public sealed record GlossaryBodyParts(ContentBody Explanation, ContentBody Example, ContentBody? LiveExample);
