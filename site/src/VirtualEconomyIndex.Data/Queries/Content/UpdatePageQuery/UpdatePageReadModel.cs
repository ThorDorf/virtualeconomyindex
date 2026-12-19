#pragma warning disable IDE0130 // The namespace is the project name plus the area folder (conventions of workstream DAT).
namespace VirtualEconomyIndex.Data.Queries.Content;

/// <summary>Everything a release page shows. <paramref name="Content"/> and <paramref name="IndexEffect"/> are null when there is no content page or no stored index value.</summary>
public sealed record UpdatePageReadModel(
    UpdatePageGameReadModel Game,
    UpdatePageUpdateReadModel Update,
    UpdatePageContentReadModel? Content,
    IReadOnlyList<UpdatePageEntityReadModel> Entities,
    UpdatePageIndexEffectReadModel? IndexEffect,
    IReadOnlyList<UpdatePageMoverReadModel> GainersSinceUpdate,
    IReadOnlyList<UpdatePageMoverReadModel> LosersSinceUpdate);
