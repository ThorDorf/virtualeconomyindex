using VirtualEconomyIndex.Web.Features.Content.Documents;

namespace VirtualEconomyIndex.Web.Pages.Glossary.Terms;

/// <summary>The terms of the glossary hub that start with one letter.</summary>
public sealed record GlossaryLetterGroup(string Letter, IReadOnlyList<ContentSummary> Terms);
