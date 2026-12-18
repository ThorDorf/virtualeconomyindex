using System.Diagnostics.CodeAnalysis;

// The folder and namespace are named "Case" by task SEO-018 and rule S1 of docs/tasks/SEO-search-plumbing.md.
[assembly: SuppressMessage(
    "Naming",
    "CA1716:Identifiers should not match keywords",
    Justification = "The namespace name follows the folder name fixed by task SEO-018; the test assembly is not consumed from Visual Basic.",
    Scope = "namespace",
    Target = "~N:VirtualEconomyIndex.Web.Tests.Seo.StructuredData.Case")]
