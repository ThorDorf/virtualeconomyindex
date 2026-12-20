using System.Text.Json;
using System.Text.Json.Serialization;

namespace VirtualEconomyIndex.Domain.Catalogue;

/// <summary>Reads and writes the frozen list <c>pilot-cards.json</c>: a JSON array of <see cref="PilotCard"/>, indented, in rank order.</summary>
public static class PilotCardList
{
    private static readonly JsonSerializerOptions Options = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.Never,
    };

    public static string Serialize(IReadOnlyList<PilotCard> cards)
    {
        ArgumentNullException.ThrowIfNull(cards);

        return JsonSerializer.Serialize(cards, Options) + "\n";
    }

    /// <exception cref="FormatException">The text is not a JSON array of pilot cards, or two entries share an oracle identifier.</exception>
    public static IReadOnlyList<PilotCard> Deserialize(string json)
    {
        ArgumentNullException.ThrowIfNull(json);

        List<PilotCard>? cards;
        try
        {
            cards = JsonSerializer.Deserialize<List<PilotCard>>(json, Options);
        }
        catch (JsonException exception)
        {
            throw new FormatException("The pilot card list is not valid JSON.", exception);
        }

        if (cards is null)
        {
            throw new FormatException("The pilot card list is empty.");
        }

        var duplicate = cards.GroupBy(card => card.OracleIdentifier, StringComparer.Ordinal).FirstOrDefault(group => group.Count() > 1);
        if (duplicate is not null)
        {
            throw new FormatException($"The pilot card list has two entries for the oracle identifier '{duplicate.Key}'.");
        }

        return cards;
    }
}
