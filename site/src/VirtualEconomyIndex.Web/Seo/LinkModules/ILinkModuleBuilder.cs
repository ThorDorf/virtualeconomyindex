namespace VirtualEconomyIndex.Web.Seo.LinkModules;

public interface ILinkModuleBuilder
{
    /// <summary>Applies the drop, cut and omit rules; returns <c>null</c> when the module is omitted.</summary>
    LinkModule? Build(string pageType, string moduleName, string currentPath, IEnumerable<LinkCandidate> candidates);
}
