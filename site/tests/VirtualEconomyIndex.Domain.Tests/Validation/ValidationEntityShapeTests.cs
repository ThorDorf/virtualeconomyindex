using System.Reflection;
using System.Text.RegularExpressions;
using VirtualEconomyIndex.Domain.Validation;

namespace VirtualEconomyIndex.Domain.Tests.Validation;

/// <summary>
/// Reflection checks of docs/tasks/DAT-data-platform.md DAT-004 step 5, applied to the validation entities, and the
/// column list of data model section 2.7.
/// </summary>
public sealed class ValidationEntityShapeTests
{
    private static readonly Type[] Entities = [typeof(ValidationEventCount), typeof(ValidationSignUp)];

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
    public void Event_count_has_the_columns_of_the_data_model_and_no_identifier_or_creation_time()
    {
        Assert.Equal(
            ["ArmKey", "EventCount", "EventDate", "EventName", "ExperimentKey"],
            PropertyNames(typeof(ValidationEventCount)));
        Assert.Equal(typeof(DateOnly), typeof(ValidationEventCount).GetProperty("EventDate")?.PropertyType);
        Assert.Equal(typeof(long), typeof(ValidationEventCount).GetProperty("EventCount")?.PropertyType);
        Assert.Null(typeof(ValidationEventCount).GetProperty("Identifier"));
        Assert.Null(typeof(ValidationEventCount).GetProperty("CreatedAtUtc"));
    }

    [Fact]
    public void Sign_up_has_the_columns_of_the_data_model()
    {
        Assert.Equal(
            ["ArmKey", "ChoiceKeys", "CreatedAtUtc", "DeleteAfterUtc", "ExperimentKey", "Identifier", "NormalizedEmail", "NotifiedAtUtc", "PageType"],
            PropertyNames(typeof(ValidationSignUp)));
        Assert.Equal(typeof(long), typeof(ValidationSignUp).GetProperty("Identifier")?.PropertyType);
        Assert.Equal(typeof(DateTime), typeof(ValidationSignUp).GetProperty("CreatedAtUtc")?.PropertyType);
        Assert.Equal(typeof(DateTime?), typeof(ValidationSignUp).GetProperty("NotifiedAtUtc")?.PropertyType);
        Assert.Equal(typeof(DateTime), typeof(ValidationSignUp).GetProperty("DeleteAfterUtc")?.PropertyType);
        Assert.Equal(typeof(string), typeof(ValidationSignUp).GetProperty("PageType")?.PropertyType);
    }

    [Fact]
    public void No_property_names_an_address_a_cookie_or_a_user()
    {
        var forbidden = new Regex("Address|Cookie|User|Session|Agent", RegexOptions.IgnoreCase);
        foreach (var entity in Entities)
        {
            foreach (var property in entity.GetProperties())
            {
                Assert.False(forbidden.IsMatch(property.Name), $"{entity.Name}.{property.Name} would identify a visitor.");
            }
        }
    }

    private static string[] PropertyNames(Type entity) =>
        entity.GetProperties(BindingFlags.Instance | BindingFlags.Public).Select(property => property.Name).Order(StringComparer.Ordinal).ToArray();
}
