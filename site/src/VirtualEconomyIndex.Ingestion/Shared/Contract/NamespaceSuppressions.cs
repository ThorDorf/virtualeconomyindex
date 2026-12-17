using System.Diagnostics.CodeAnalysis;

// The namespace VirtualEconomyIndex.Ingestion.Shared is fixed by the architecture (section 5.1) and by task ING-002.
[assembly: SuppressMessage(
    "Naming",
    "CA1716:Identifiers should not match keywords",
    Justification = "The namespace name is fixed by docs/06-architecture.md section 5.1; the assembly is not consumed from Visual Basic.",
    Scope = "namespace",
    Target = "~N:VirtualEconomyIndex.Ingestion.Shared")]
