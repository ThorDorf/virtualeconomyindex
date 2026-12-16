using System.Xml.Linq;

namespace VirtualEconomyIndex.Domain.Tests.Architecture;

/// <summary>
/// Enforces the dependency rules of docs/06-architecture.md section 2.1 and the
/// "Choices" table of docs/tasks/FND-foundation.md on every project under site/src/.
/// </summary>
public sealed class ProjectReferenceTests
{
    private static readonly Dictionary<string, string[]> AllowedProjectReferences = new(StringComparer.Ordinal)
    {
        ["VirtualEconomyIndex.Domain"] = [],
        ["VirtualEconomyIndex.Data"] = ["VirtualEconomyIndex.Domain"],
        ["VirtualEconomyIndex.Ingestion"] = ["VirtualEconomyIndex.Domain", "VirtualEconomyIndex.Data"],
        ["VirtualEconomyIndex.Notifications"] = ["VirtualEconomyIndex.Domain", "VirtualEconomyIndex.Data"],
        ["VirtualEconomyIndex.Worker"] =
        [
            "VirtualEconomyIndex.Domain",
            "VirtualEconomyIndex.Data",
            "VirtualEconomyIndex.Ingestion",
            "VirtualEconomyIndex.Notifications",
        ],
        ["VirtualEconomyIndex.Api"] = ["VirtualEconomyIndex.Domain", "VirtualEconomyIndex.Data"],
        ["VirtualEconomyIndex.Web"] =
        [
            "VirtualEconomyIndex.Domain",
            "VirtualEconomyIndex.Data",
            "VirtualEconomyIndex.Api",
            "VirtualEconomyIndex.Worker",
        ],
    };

    [Fact]
    public void Every_project_reference_is_in_the_allowed_table()
    {
        var violations = new List<string>();
        foreach (var projectFile in SourceProjectFiles())
        {
            var projectName = Path.GetFileNameWithoutExtension(projectFile);
            if (!AllowedProjectReferences.TryGetValue(projectName, out var allowed))
            {
                continue;
            }

            foreach (var referencedName in ProjectReferenceNames(projectFile))
            {
                if (!allowed.Contains(referencedName, StringComparer.Ordinal))
                {
                    violations.Add($"{projectName} references {referencedName}, which is not allowed.");
                }
            }
        }

        Assert.True(violations.Count == 0, string.Join(Environment.NewLine, violations));
    }

    [Fact]
    public void Every_source_folder_has_a_table_entry()
    {
        var sourceDirectory = Path.Combine(FindSiteDirectory(), "src");
        var missing = Directory.GetDirectories(sourceDirectory)
            .Select(Path.GetFileName)
            .OfType<string>()
            .Where(folderName => !AllowedProjectReferences.ContainsKey(folderName))
            .Order(StringComparer.Ordinal)
            .ToList();

        Assert.True(
            missing.Count == 0,
            "Source folders without an entry in the allowed reference table: " + string.Join(", ", missing));
    }

    [Fact]
    public void Every_table_entry_has_a_project_file()
    {
        var projectNames = SourceProjectFiles().Select(Path.GetFileNameWithoutExtension).ToHashSet(StringComparer.Ordinal);
        var missing = AllowedProjectReferences.Keys.Where(name => !projectNames.Contains(name)).ToList();

        Assert.True(missing.Count == 0, "Table entries without a project file: " + string.Join(", ", missing));
    }

    [Fact]
    public void Domain_has_no_package_or_framework_reference()
    {
        var domainProjectFile = SourceProjectFiles()
            .Single(file => Path.GetFileNameWithoutExtension(file) == "VirtualEconomyIndex.Domain");
        var document = XDocument.Load(domainProjectFile);
        var references = document.Descendants()
            .Where(element => element.Name.LocalName is "PackageReference" or "FrameworkReference")
            .Select(element => $"{element.Name.LocalName} {element.Attribute("Include")?.Value}")
            .ToList();

        Assert.True(
            references.Count == 0,
            "VirtualEconomyIndex.Domain must have no package or framework reference: " + string.Join(", ", references));
    }

    [Fact]
    public void Only_Web_has_a_Program_file()
    {
        var sourceDirectory = Path.Combine(FindSiteDirectory(), "src");
        var projectsWithProgram = Directory.GetDirectories(sourceDirectory)
            .Where(projectDirectory => SourceFiles(projectDirectory)
                .Any(file => string.Equals(Path.GetFileName(file), "Program.cs", StringComparison.OrdinalIgnoreCase)))
            .Select(Path.GetFileName)
            .OfType<string>()
            .Order(StringComparer.Ordinal)
            .ToList();

        Assert.Equal(["VirtualEconomyIndex.Web"], projectsWithProgram);
    }

    [Fact]
    public void No_package_reference_has_a_version_attribute()
    {
        var violations = SourceProjectFiles()
            .SelectMany(projectFile => XDocument.Load(projectFile).Descendants()
                .Where(element => element.Name.LocalName == "PackageReference" && element.Attribute("Version") is not null)
                .Select(element =>
                    $"{Path.GetFileNameWithoutExtension(projectFile)} sets a version on {element.Attribute("Include")?.Value}."))
            .ToList();

        Assert.True(violations.Count == 0, string.Join(Environment.NewLine, violations));
    }

    private static IEnumerable<string> ProjectReferenceNames(string projectFile)
    {
        return XDocument.Load(projectFile).Descendants()
            .Where(element => element.Name.LocalName == "ProjectReference")
            .Select(element => element.Attribute("Include")?.Value ?? string.Empty)
            .Select(include => Path.GetFileNameWithoutExtension(include.Replace('\\', '/')))
            .Where(name => name.Length > 0);
    }

    private static List<string> SourceProjectFiles()
    {
        var sourceDirectory = Path.Combine(FindSiteDirectory(), "src");
        return Directory.GetDirectories(sourceDirectory)
            .SelectMany(projectDirectory => Directory.GetFiles(projectDirectory, "*.csproj"))
            .Order(StringComparer.Ordinal)
            .ToList();
    }

    private static IEnumerable<string> SourceFiles(string projectDirectory)
    {
        return Directory.EnumerateFiles(projectDirectory, "*.cs", SearchOption.AllDirectories)
            .Where(file =>
            {
                var relativePath = Path.GetRelativePath(projectDirectory, file).Replace('\\', '/');
                return !relativePath.StartsWith("bin/", StringComparison.Ordinal)
                    && !relativePath.StartsWith("obj/", StringComparison.Ordinal);
            });
    }

    private static string FindSiteDirectory()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null)
        {
            if (File.Exists(Path.Combine(directory.FullName, "VirtualEconomyIndex.slnx")))
            {
                return directory.FullName;
            }

            directory = directory.Parent;
        }

        throw new InvalidOperationException(
            "VirtualEconomyIndex.slnx was not found above " + AppContext.BaseDirectory + ".");
    }
}
