using System.Reflection;
using VirtualEconomyIndex.Web.Components.ChartRendering;

namespace VirtualEconomyIndex.Web.Tests.Components.ChartRendering;

/// <summary>The chart rendering code is pure: no type in its folder references ASP.NET Core MVC.</summary>
public sealed class ChartRenderingDependencyTests
{
    private const string MvcNamespace = "Microsoft.AspNetCore.Mvc";

    private const BindingFlags AllMembers =
        BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;

    public static TheoryData<Type> ChartRenderingTypes() => new(
        typeof(ChartPoint),
        typeof(NamedSeries),
        typeof(ChartRange),
        typeof(ChartUnit),
        typeof(global::VirtualEconomyIndex.Web.Components.ChartRendering.ChartRendering),
        typeof(ChartSeriesPath),
        typeof(ChartTick),
        typeof(ChartLastValue),
        typeof(ChartDataTableRow),
        typeof(ChartDataTableCell),
        typeof(NiceScale),
        typeof(LargestTriangleThreeBuckets),
        typeof(GapFiller),
        typeof(SvgChartRenderer),
        typeof(ChartSummaryBuilder),
        typeof(ChartDataTableBuilder),
        typeof(ChartRenderingServiceCollectionExtensions),
        typeof(ChartRenderingModule));

    [Theory]
    [MemberData(nameof(ChartRenderingTypes))]
    public void The_type_references_no_mvc_type(Type type)
    {
        var referenced = new List<Type>();
        AddWithNested(type, referenced);

        var mvcTypes = referenced
            .Where(candidate => candidate.Namespace?.StartsWith(MvcNamespace, StringComparison.Ordinal) == true)
            .Select(candidate => candidate.FullName)
            .Distinct()
            .ToList();
        Assert.Empty(mvcTypes);
    }

    [Fact]
    public void The_source_files_name_no_mvc_namespace()
    {
        var folder = Path.Combine(RepositoryRoot(), "site", "src", "VirtualEconomyIndex.Web", "Components", "ChartRendering");
        var files = Directory.GetFiles(folder, "*.cs");

        Assert.NotEmpty(files);
        Assert.All(files, file => Assert.DoesNotContain(MvcNamespace, File.ReadAllText(file), StringComparison.Ordinal));
    }

    private static void AddWithNested(Type type, List<Type> referenced)
    {
        AddReferences(type, referenced);
        foreach (var nested in type.GetNestedTypes(AllMembers))
        {
            AddWithNested(nested, referenced);
        }
    }

    private static void AddReferences(Type type, List<Type> referenced)
    {
        if (type.BaseType is not null)
        {
            referenced.Add(type.BaseType);
        }

        referenced.AddRange(type.GetInterfaces());
        referenced.AddRange(type.GetFields(AllMembers).Select(field => field.FieldType));
        referenced.AddRange(type.GetProperties(AllMembers).Select(property => property.PropertyType));
        foreach (var method in type.GetMethods(AllMembers).Cast<MethodBase>().Concat(type.GetConstructors(AllMembers)))
        {
            if (method is MethodInfo methodInfo)
            {
                referenced.Add(methodInfo.ReturnType);
            }

            referenced.AddRange(method.GetParameters().Select(parameter => parameter.ParameterType));
            var body = method.GetMethodBody();
            if (body is not null)
            {
                referenced.AddRange(body.LocalVariables.Select(local => local.LocalType));
            }
        }

        referenced.AddRange(type.GetCustomAttributesData().Select(attribute => attribute.AttributeType));
    }

    private static string RepositoryRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "site", "VirtualEconomyIndex.slnx")))
        {
            directory = directory.Parent;
        }

        return directory?.FullName ?? throw new InvalidOperationException("The repository root was not found.");
    }
}
