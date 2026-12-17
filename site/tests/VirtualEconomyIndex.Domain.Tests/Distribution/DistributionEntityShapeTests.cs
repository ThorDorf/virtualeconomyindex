using System.Reflection;
using System.Text.RegularExpressions;
using VirtualEconomyIndex.Domain.Distribution;

namespace VirtualEconomyIndex.Domain.Tests.Distribution;

/// <summary>
/// Reflection checks of docs/tasks/DAT-data-platform.md DAT-004 step 5, applied to the distribution entities,
/// and the enumeration values of data model section 2.6 and 2.8.
/// </summary>
public sealed class DistributionEntityShapeTests
{
    private static readonly Type[] Entities = [typeof(DistributionPost), typeof(OperationalFlag)];

    private static void AssertEnumerationNames<TEnum>(string commaSeparatedNames) where TEnum : struct, Enum =>
        Assert.Equal(commaSeparatedNames, string.Join(",", Enum.GetNames<TEnum>()));

    [Fact]
    public void Every_entity_has_only_auto_properties_and_a_public_parameterless_constructor()
    {
        foreach (var entity in Entities)
        {
            Assert.True(entity.GetConstructor(Type.EmptyTypes) is { IsPublic: true }, $"{entity.Name} needs a public parameterless constructor.");

            var behaviour = entity
                .GetMethods(BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly)
                .Where(method => !method.IsSpecialName)
                .Select(method => method.Name)
                .ToList();
            Assert.True(behaviour.Count == 0, $"{entity.Name} has methods: {string.Join(", ", behaviour)}.");

            foreach (var property in entity.GetProperties(BindingFlags.Instance | BindingFlags.Public))
            {
                Assert.True(property.GetMethod is { IsPublic: true } && property.SetMethod is { IsPublic: true },
                    $"{entity.Name}.{property.Name} must be read-write and public.");
            }
        }
    }

    [Fact]
    public void No_property_name_contains_Id_as_a_word_part()
    {
        var pattern = new Regex("Id([A-Z]|$)");
        foreach (var entity in Entities)
        {
            foreach (var property in entity.GetProperties())
            {
                Assert.False(pattern.IsMatch(property.Name), $"{entity.Name}.{property.Name} uses Id instead of Identifier.");
            }
        }
    }

    [Fact]
    public void Operational_flag_has_its_own_key_and_no_identifier()
    {
        Assert.Null(typeof(OperationalFlag).GetProperty("Identifier"));
        Assert.Null(typeof(OperationalFlag).GetProperty("CreatedAtUtc"));
        Assert.Equal(typeof(string), typeof(OperationalFlag).GetProperty("FlagName")?.PropertyType);
    }

    [Fact]
    public void Distribution_post_has_identifier_and_the_columns_added_by_section_2_8()
    {
        Assert.Equal(typeof(long), typeof(DistributionPost).GetProperty("Identifier")?.PropertyType);
        Assert.Equal(typeof(DateTime), typeof(DistributionPost).GetProperty("CreatedAtUtc")?.PropertyType);
        Assert.Equal(typeof(string), typeof(DistributionPost).GetProperty("LanguageCode")?.PropertyType);
        Assert.Equal(typeof(DateTime?), typeof(DistributionPost).GetProperty("HoldNotifiedAtUtc")?.PropertyType);
    }

    [Fact]
    public void Enumeration_values_match_the_data_model()
    {
        AssertEnumerationNames<DistributionPostState>("Draft,Held,Sent,Failed,Cancelled");
        AssertEnumerationNames<DistributionApprovalState>("NotRequired,Pending,Approved,Rejected");
    }

    [Fact]
    public void Distribution_paused_flag_name_is_the_data_model_key()
    {
        Assert.Equal("DistributionPaused", OperationalFlagNames.DistributionPaused);
    }
}
