#pragma warning disable IDE0130 // The namespace is the project name plus the area folder (conventions of workstream DAT).
namespace VirtualEconomyIndex.Data.Queries.Content;

public sealed record UpdatePageGameReadModel(short Identifier, string Slug, string Name);
