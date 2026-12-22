#pragma warning disable IDE0130 // The namespace is the project name plus the area folder (conventions of workstream DAT).
namespace VirtualEconomyIndex.Data.Queries.Content;

/// <param name="TopicSlug">The topic.</param>
/// <param name="AsOfUtc">The time of the newest figure; <c>null</c> when no figure has a value.</param>
/// <param name="Figures">Every figure of the topic. One without data has <c>null</c> values and is never left out.</param>
public sealed record StatisticsReadModel(string TopicSlug, DateTime? AsOfUtc, IReadOnlyList<StatisticsFigureReadModel> Figures);
