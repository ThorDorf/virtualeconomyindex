namespace VirtualEconomyIndex.Data.Tests.Composition.Discovery;

/// <summary>Added to the service collection by each fixture feature module, so tests can see which modules ran.</summary>
public sealed record DiscoveryFixtureRegistration(Type ModuleType);
