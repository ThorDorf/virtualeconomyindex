using VirtualEconomyIndex.Domain.Site;

namespace VirtualEconomyIndex.Web.Seo.LinkModules;

/// <summary>A possible link chosen by a page task: its anchor text, its path and the index state of its target.</summary>
public sealed record LinkCandidate(string Text, string Path, IndexState TargetState);
