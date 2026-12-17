using VirtualEconomyIndex.Domain.Catalogue;

namespace VirtualEconomyIndex.Domain.Tests.Catalogue;

public sealed class GameAttributeSerializerTests
{
    [Fact]
    public void VariantAttributesSerializeToDocumentedJson()
    {
        var json = GameAttributeSerializer.Serialize(new CounterStrike2VariantAttributes(Exterior.FieldTested, true, false));

        Assert.Equal("{\"exterior\":\"FieldTested\",\"isStatTrak\":true,\"isSouvenir\":false}", json);
        Assert.Equal(
            new CounterStrike2VariantAttributes(Exterior.FieldTested, true, false),
            GameAttributeSerializer.Deserialize<CounterStrike2VariantAttributes>(json));
    }

    [Fact]
    public void ItemAttributesSerializeToDocumentedJson()
    {
        var attributes = new CounterStrike2ItemAttributes("AK-47", "Redline", 0.1m, 0.7m);
        var json = GameAttributeSerializer.Serialize(attributes);

        Assert.Equal("{\"weaponName\":\"AK-47\",\"finishName\":\"Redline\",\"minimumFloat\":0.1,\"maximumFloat\":0.7}", json);
        Assert.Equal(attributes, GameAttributeSerializer.Deserialize<CounterStrike2ItemAttributes>(json));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public void DeserializeReturnsDefaultForMissingJson(string? json)
    {
        Assert.Null(GameAttributeSerializer.Deserialize<CounterStrike2ItemAttributes>(json));
    }
}
