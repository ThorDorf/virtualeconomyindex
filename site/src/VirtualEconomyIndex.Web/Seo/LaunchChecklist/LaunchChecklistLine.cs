namespace VirtualEconomyIndex.Web.Seo.LaunchChecklist;

/// <summary>One line of the launch checklist and how it is covered.</summary>
/// <param name="Name">A short name, printed by the command.</param>
/// <param name="Line">The line of the playbook, shortened.</param>
/// <param name="CheckNames">The checks that cover the line or a part of it; empty when a person has to look at all of it.</param>
/// <param name="ManualPart">What no check covers and where to look; <see langword="null"/> when the checks cover the line.</param>
public sealed record LaunchChecklistLine(string Name, string Line, IReadOnlyList<string> CheckNames, string? ManualPart);
