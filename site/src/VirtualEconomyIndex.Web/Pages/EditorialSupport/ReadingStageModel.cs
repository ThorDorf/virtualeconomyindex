using VirtualEconomyIndex.Web.Components.Breadcrumb;
using VirtualEconomyIndex.Web.Features.Content.Documents;

namespace VirtualEconomyIndex.Web.Pages.EditorialSupport;

/// <summary>The opening of a text page without an item: its name beside a picture (<see cref="Showcase.EditorialShowcaseOptions"/>).</summary>
/// <param name="Document">The content file, whose address chooses the drawing.</param>
/// <param name="Heading">The heading of the page.</param>
/// <param name="Lead">The line below the heading, or null.</param>
/// <param name="Trail">The breadcrumb.</param>
public sealed record ReadingStageModel(ContentDocument Document, string Heading, string? Lead, IReadOnlyList<BreadcrumbItem> Trail);
