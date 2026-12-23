#pragma warning disable IDE0130 // The namespace is the project name plus the area folder (conventions of workstream DAT).
namespace VirtualEconomyIndex.Data.Queries.Pricing;

public sealed record MoversGameReadModel(short Identifier, string Slug, string Name, string ShortName);
