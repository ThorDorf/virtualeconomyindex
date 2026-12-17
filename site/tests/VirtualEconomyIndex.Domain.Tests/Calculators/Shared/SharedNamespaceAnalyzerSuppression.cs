using System.Diagnostics.CodeAnalysis;

// The test folder and namespace mirror the production folder "Shared" (docs/tasks/TLS-tools.md, TLS-001).
// Rule CA1716 flags namespaces that match a reserved keyword in other languages; the name is kept on purpose.
[assembly: SuppressMessage(
    "Naming",
    "CA1716:Identifiers should not match keywords",
    Justification = "The shared calculator test namespace mirrors the Shared production namespace named by TLS-001.",
    Scope = "namespace",
    Target = "~N:VirtualEconomyIndex.Domain.Tests.Calculators.Shared")]
