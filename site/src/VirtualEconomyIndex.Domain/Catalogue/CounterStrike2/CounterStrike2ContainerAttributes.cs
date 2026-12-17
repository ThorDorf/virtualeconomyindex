#pragma warning disable IDE0130
namespace VirtualEconomyIndex.Domain.Catalogue;

public sealed record CounterStrike2ContainerAttributes(decimal StatTrakProbability, bool RequiresKey) : IContainerAttributes;
