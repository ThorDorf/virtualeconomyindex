using System.Diagnostics.CodeAnalysis;

// The folder and namespace are named "Case" by task WEB-027 (owned test paths).
[assembly: SuppressMessage(
    "Naming",
    "CA1716:Identifiers should not match keywords",
    Justification = "The namespace name mirrors the folder name fixed by task WEB-027; the assembly is not consumed from Visual Basic.",
    Scope = "namespace",
    Target = "~N:VirtualEconomyIndex.Web.Tests.Pages.Containers.Case")]
