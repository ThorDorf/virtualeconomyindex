namespace VirtualEconomyIndex.Data.Queries;

/// <summary>One step of a breadcrumb. <paramref name="Path"/> is null when the page of the step is not served.</summary>
public sealed record BreadcrumbEntryReadModel(string Name, string? Path);
