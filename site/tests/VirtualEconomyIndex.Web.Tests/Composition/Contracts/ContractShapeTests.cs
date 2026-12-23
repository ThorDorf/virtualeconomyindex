using System.Reflection;
using VirtualEconomyIndex.Web.Components.Navigation;
using VirtualEconomyIndex.Web.Seo.Sitemaps;

namespace VirtualEconomyIndex.Web.Tests.Composition.Contracts;

/// <summary>Pins the sitemap and navigation contracts to architecture section 2.3.</summary>
public sealed class ContractShapeTests
{
    [Fact]
    public void ISitemapSectionProvider_members()
    {
        var type = typeof(ISitemapSectionProvider);

        var property = Assert.Single(type.GetProperties());
        Assert.Equal(nameof(ISitemapSectionProvider.SectionName), property.Name);
        Assert.Equal(typeof(string), property.PropertyType);
        Assert.False(property.CanWrite);

        Assert.Equal(
            ["GetFilesAsync", "GetUrlsAsync", "get_SectionName"],
            type.GetMethods().Select(method => method.Name).Order(StringComparer.Ordinal));
        AssertMethod(type, nameof(ISitemapSectionProvider.GetFilesAsync), typeof(Task<IReadOnlyList<SitemapFile>>), typeof(CancellationToken));
        AssertMethod(type, nameof(ISitemapSectionProvider.GetUrlsAsync), typeof(IAsyncEnumerable<SitemapUrl>), typeof(string), typeof(CancellationToken));
    }

    [Fact]
    public void SitemapFile_members()
    {
        AssertSealedRecord(typeof(SitemapFile), ("FileName", typeof(string)), ("LastModifiedUtc", typeof(DateTime)));
    }

    [Fact]
    public void SitemapUrl_members()
    {
        AssertSealedRecord(typeof(SitemapUrl), ("Path", typeof(string)), ("LastModifiedUtc", typeof(DateTime)));
    }

    [Fact]
    public void INavigationEntryProvider_members()
    {
        var type = typeof(INavigationEntryProvider);

        Assert.Empty(type.GetProperties());
        Assert.Single(type.GetMethods());
        AssertMethod(type, nameof(INavigationEntryProvider.GetEntriesAsync), typeof(ValueTask<IReadOnlyList<NavigationEntry>>), typeof(CancellationToken));
    }

    [Fact]
    public void NavigationEntry_members()
    {
        AssertSealedRecord(
            typeof(NavigationEntry),
            ("Area", typeof(NavigationArea)),
            ("LabelResourceKey", typeof(string)),
            ("ResourceType", typeof(Type)),
            ("Path", typeof(string)),
            ("Order", typeof(int)),
            ("ParentPath", typeof(string)));

        var parentPath = typeof(NavigationEntry).GetProperty(nameof(NavigationEntry.ParentPath))!;
        Assert.Equal(NullabilityState.Nullable, new NullabilityInfoContext().Create(parentPath).ReadState);
        var path = typeof(NavigationEntry).GetProperty(nameof(NavigationEntry.Path))!;
        Assert.Equal(NullabilityState.NotNull, new NullabilityInfoContext().Create(path).ReadState);
    }

    [Fact]
    public void NavigationArea_values()
    {
        Assert.Equal(
            ["Header", "HeaderGameMenu", "Game", "Footer", "AccountMenu"],
            Enum.GetNames<NavigationArea>());
        Assert.Equal(typeof(int), Enum.GetUnderlyingType(typeof(NavigationArea)));
    }

    private static void AssertMethod(Type type, string name, Type returnType, params Type[] parameterTypes)
    {
        var method = type.GetMethod(name);
        Assert.NotNull(method);
        Assert.Equal(returnType, method.ReturnType);
        Assert.Equal(parameterTypes, method.GetParameters().Select(parameter => parameter.ParameterType));
    }

    private static void AssertSealedRecord(Type type, params (string Name, Type Type)[] members)
    {
        Assert.True(type.IsSealed);
        Assert.NotNull(type.GetMethod("<Clone>$"));

        var constructor = Assert.Single(type.GetConstructors(), candidate => candidate.GetParameters().All(parameter => parameter.ParameterType != type));
        Assert.Equal(
            members.Select(member => (member.Name, member.Type)),
            constructor.GetParameters().Select(parameter => (parameter.Name!, parameter.ParameterType)));

        Assert.Equal(
            members.Select(member => member.Name).Order(StringComparer.Ordinal),
            type.GetProperties().Select(property => property.Name).Order(StringComparer.Ordinal));
        foreach (var (name, memberType) in members)
        {
            Assert.Equal(memberType, type.GetProperty(name)!.PropertyType);
        }
    }
}
