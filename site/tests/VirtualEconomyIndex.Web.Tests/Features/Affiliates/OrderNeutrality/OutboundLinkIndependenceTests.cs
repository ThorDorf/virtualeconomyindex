using System.Reflection;
using VirtualEconomyIndex.Data.Queries.Pricing;
using VirtualEconomyIndex.Web.Features.Affiliates.Links;

namespace VirtualEconomyIndex.Web.Tests.Features.Affiliates.OrderNeutrality;

/// <summary>
/// The data layer never sees the outbound link (<see cref="OutboundMarketplaceLink"/>), which carries the affiliate flag. The
/// comparison query therefore cannot order or highlight by it (plan section 5.2 rule 7, decision MON-5).
/// </summary>
public sealed class OutboundLinkIndependenceTests
{
    [Fact]
    public void No_type_of_the_data_assembly_refers_to_the_outbound_link()
    {
        Assembly dataAssembly = typeof(IMarketplaceComparisonQuery).Assembly;
        Type outboundLinkType = typeof(OutboundMarketplaceLink);
        Type[] dataTypes = GetLoadableTypes(dataAssembly);

        Assert.Contains(typeof(IMarketplaceComparisonQuery), dataTypes);
        Assert.Contains(typeof(MarketplaceComparisonRowReadModel), dataTypes);

        var referencingTypes = dataTypes
            .Where(dataType => RefersTo(dataType, outboundLinkType))
            .Select(dataType => dataType.FullName)
            .ToList();

        Assert.Empty(referencingTypes);
    }

    private static Type[] GetLoadableTypes(Assembly assembly)
    {
        try
        {
            return assembly.GetTypes();
        }
        catch (ReflectionTypeLoadException exception)
        {
            return exception.Types.Where(type => type is not null).Select(type => type!).ToArray();
        }
    }

    private static bool RefersTo(Type dataType, Type target)
    {
        const BindingFlags AllMembers = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;

        var candidates = new List<Type?> { dataType.BaseType };
        candidates.AddRange(dataType.GetInterfaces());
        candidates.AddRange(dataType.GetFields(AllMembers).Select(field => field.FieldType));
        candidates.AddRange(dataType.GetProperties(AllMembers).Select(property => property.PropertyType));
        candidates.AddRange(dataType.GetEvents(AllMembers).Select(eventInfo => eventInfo.EventHandlerType));
        candidates.AddRange(dataType.GetConstructors(AllMembers).SelectMany(constructor => constructor.GetParameters()).Select(parameter => parameter.ParameterType));
        foreach (var method in dataType.GetMethods(AllMembers))
        {
            candidates.Add(method.ReturnType);
            candidates.AddRange(method.GetParameters().Select(parameter => parameter.ParameterType));
        }

        var visited = new HashSet<Type>();
        return candidates.Any(candidate => candidate is not null && Mentions(candidate, target, visited));
    }

    private static bool Mentions(Type candidate, Type target, HashSet<Type> visited)
    {
        if (candidate == target)
        {
            return true;
        }

        if (!visited.Add(candidate))
        {
            return false;
        }

        if (candidate.HasElementType && candidate.GetElementType() is { } elementType && Mentions(elementType, target, visited))
        {
            return true;
        }

        return candidate.IsGenericType && candidate.GetGenericArguments().Any(argument => Mentions(argument, target, visited));
    }
}
