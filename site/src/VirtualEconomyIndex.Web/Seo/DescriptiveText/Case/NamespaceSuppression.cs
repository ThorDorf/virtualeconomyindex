using System.Diagnostics.CodeAnalysis;

[assembly: SuppressMessage(
    "Naming",
    "CA1716:Identifiers should not match keywords",
    Justification = "The task SEO-028 fixes the folder Seo/DescriptiveText/Case/, and the localizer finds the resource files by the namespace of the family class, so the namespace must end in Case.",
    Scope = "namespace",
    Target = "~N:VirtualEconomyIndex.Web.Seo.DescriptiveText.Case")]
