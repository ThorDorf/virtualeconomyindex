namespace VirtualEconomyIndex.Domain.Calculators.WhatIfPurchase;

/// <summary>
/// What an amount spent at one price is worth at a later price. <see cref="Quantity"/> is a decimal number of items, because
/// the calculation is proportional; <see cref="ChangeCents"/> and <see cref="ChangePercent"/> are negative for a loss.
/// </summary>
public sealed record WhatIfPurchaseResult(decimal Quantity, long WorthCents, long ChangeCents, decimal ChangePercent);
