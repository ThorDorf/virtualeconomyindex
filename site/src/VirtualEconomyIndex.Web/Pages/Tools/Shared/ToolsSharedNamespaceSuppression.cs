using System.Diagnostics.CodeAnalysis;

[assembly: SuppressMessage(
    "Naming",
    "CA1716:Identifiers should not match keywords",
    Scope = "namespace",
    Target = "~N:VirtualEconomyIndex.Web.Pages.Tools.Shared",
    Justification = "The folder name Shared is fixed by task TLS-004, and the resource lookup of IStringLocalizer<ToolShared> needs the namespace to mirror the folder; the namespace is never used from Visual Basic.")]
