namespace VirtualEconomyIndex.Web.Pages.Support;

/// <summary>One section ready to render: its order, its partial and the model built for it.</summary>
public sealed record RenderedPageSection(int Order, string PartialPath, object Model);
