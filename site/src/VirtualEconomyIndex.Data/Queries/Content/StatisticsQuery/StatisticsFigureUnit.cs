#pragma warning disable IDE0130 // The namespace is the project name plus the area folder (conventions of workstream DAT).
namespace VirtualEconomyIndex.Data.Queries.Content;

public enum StatisticsFigureUnit
{
    /// <summary>United States dollars.</summary>
    Money,

    /// <summary>A change with its sign.</summary>
    ChangePercent,

    /// <summary>A share or a fee, without a sign.</summary>
    Percent,

    Count,

    IndexValue,

    /// <summary>The day the figures of the topic were observed.</summary>
    Date,

    Text,
}
