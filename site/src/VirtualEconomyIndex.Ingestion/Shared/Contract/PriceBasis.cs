namespace VirtualEconomyIndex.Ingestion.Shared;

public enum PriceBasis
{
    /// <summary>The lowest ask is what a buyer pays, before payment-method charges.</summary>
    BuyerPays,

    /// <summary>The marketplace adds a buyer fee on top of the lowest ask.</summary>
    BeforeBuyerFee,
}
