#pragma warning disable IDE0130 // The namespace is the project name plus the area folder (conventions of workstream DAT).
namespace VirtualEconomyIndex.Data.Queries.Content;

/// <param name="TopicSlug">The topic.</param>
/// <param name="AsOfUtc">When the prices or fees of the topic were observed; <c>null</c> when there are none.</param>
/// <param name="Figures">Every figure of the topic. One without data has <c>null</c> values and is never left out.</param>
public sealed record StatisticsReadModel(string TopicSlug, DateTime? AsOfUtc, IReadOnlyList<StatisticsFigureReadModel> Figures);
