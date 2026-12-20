namespace VirtualEconomyIndex.Worker.Jobs.IndexCalculationJob.Contracts;

/// <summary>One variant chosen by an <see cref="IIndexSelectionRule"/>.</summary>
/// <param name="VariantIdentifier">The variant.</param>
/// <param name="WeightingValue">The value its weight is proportional to (for example its listed market capitalisation; 1 for equal weights).</param>
public sealed record IndexCandidate(int VariantIdentifier, decimal WeightingValue);
