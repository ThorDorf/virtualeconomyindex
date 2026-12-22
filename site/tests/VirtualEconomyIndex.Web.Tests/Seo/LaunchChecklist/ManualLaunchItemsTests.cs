using System.Text.RegularExpressions;
using VirtualEconomyIndex.Web.Seo.LaunchChecklist;
using VirtualEconomyIndex.Web.Tests.Styles;

namespace VirtualEconomyIndex.Web.Tests.Seo.LaunchChecklist;

/// <summary>Every line of playbook section 11.1 is covered by a named check or listed for a person.</summary>
public sealed class ManualLaunchItemsTests
{
    [Fact]
    public void Every_line_of_the_launch_checklist_is_covered()
    {
        var playbook = File.ReadAllText(Path.Combine(
            RepositoryPaths.SiteDirectory(), "..", "docs", "03-search-engine-optimisation-playbook.md"));
        var section = playbook[playbook.IndexOf("### 11.1", StringComparison.Ordinal)..playbook.IndexOf("### 11.2", StringComparison.Ordinal)];
        var checklistLineCount = Regex.Count(section, @"^- \[ \] ", RegexOptions.Multiline);
        var checkNames = typeof(ILaunchCheck).Assembly.GetTypes()
            .Where(type => type is { IsClass: true, IsAbstract: false } && type.IsAssignableTo(typeof(ILaunchCheck)))
            .Select(type => type.Name)
            .ToHashSet(StringComparer.Ordinal);

        // Task SEO-034 says 21; section 11.1 holds 8 phase 0 and 14 phase 1 lines.
        Assert.Equal(22, checklistLineCount);
        Assert.Equal(checklistLineCount, ManualLaunchItems.Lines.Count);
        Assert.Equal(ManualLaunchItems.Lines.Count, ManualLaunchItems.Lines.Select(line => line.Name).Distinct(StringComparer.Ordinal).Count());
        Assert.All(ManualLaunchItems.Lines, line =>
        {
            Assert.True(line.CheckNames.Count > 0 || line.ManualPart is not null, line.Name);
            Assert.All(line.CheckNames, name => Assert.Contains(name, checkNames));
        });
        Assert.Equal(checkNames.Order(StringComparer.Ordinal), ManualLaunchItems.Lines.SelectMany(line => line.CheckNames).Distinct().Order(StringComparer.Ordinal));
        Assert.Equal("upgrade, MIN-6", ManualLaunchItems.Upgrades.ManualPart);
    }
}
