using System.Diagnostics.CodeAnalysis;

// The folder and namespace are named "Shared" by the task specification (docs/tasks/TLS-tools.md, TLS-001).
// Rule CA1716 flags namespaces that match a reserved keyword in other languages; the name is kept on purpose.
[assembly: SuppressMessage(
    "Naming",
    "CA1716:Identifiers should not match keywords",
    Justification = "The shared calculator namespace is named Shared by the TLS-001 specification.",
    Scope = "namespace",
    Target = "~N:VirtualEconomyIndex.Domain.Calculators.Shared")]
