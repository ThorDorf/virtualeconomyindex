using System.Diagnostics.CodeAnalysis;

[assembly: SuppressMessage(
    "Naming",
    "CA1716:Identifiers should not match keywords",
    Scope = "namespace",
    Target = "~N:VirtualEconomyIndex.Web.Pages.Tools.Shared.MarketplaceFees",
    Justification = "The namespace mirrors the folder Pages/Tools/Shared/MarketplaceFees fixed by task TLS-010 (the same reason as ToolsSharedNamespaceSuppression); it is never used from Visual Basic.")]
