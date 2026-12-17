using System.Diagnostics.CodeAnalysis;

// Test namespaces follow the folder names of the project under test, which include Shared (architecture section 5.1).
[assembly: SuppressMessage(
    "Naming",
    "CA1716:Identifiers should not match keywords",
    Justification = "The namespace follows the folder of the type under test, whose name is fixed by docs/06-architecture.md section 5.1.",
    Scope = "namespace",
    Target = "~N:VirtualEconomyIndex.Ingestion.Tests.Shared")]
[assembly: SuppressMessage(
    "Naming",
    "CA1716:Identifiers should not match keywords",
    Justification = "The namespace follows the folder of the type under test, whose name is fixed by docs/06-architecture.md section 5.1.",
    Scope = "namespace",
    Target = "~N:VirtualEconomyIndex.Ingestion.Tests.Shared.Contract")]
