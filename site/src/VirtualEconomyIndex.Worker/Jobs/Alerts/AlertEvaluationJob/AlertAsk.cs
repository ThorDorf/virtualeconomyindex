namespace VirtualEconomyIndex.Worker.Jobs.Alerts.AlertEvaluationJob;

/// <summary>The lowest listing of one marketplace.</summary>
internal sealed record AlertAsk(short MarketplaceIdentifier, string MarketplaceName, decimal Price, DateTime ObservedAtUtc);
