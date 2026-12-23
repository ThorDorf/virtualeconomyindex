#pragma warning disable IDE0130 // The namespace is the project name plus the area folder (conventions of workstream DAT).
namespace VirtualEconomyIndex.Data.Queries;

/// <summary>The closes of one variant as the database sends them: a JSON list of pairs, days after the first date and price.</summary>
internal sealed class DailyClosesRow
{
    public int VariantIdentifier { get; set; }

    public string Closes { get; set; } = string.Empty;
}
