namespace VirtualEconomyIndex.Worker.Jobs.ReferencePriceJob;

/// <summary>
/// A further step of <see cref="ReferencePriceJob"/>, registered by its own module (ING-031 adds one). The job calls every
/// registered step, in ascending <see cref="Order"/>, after it has written the <c>reference_prices</c> rows of a batch, once
/// per batch. A batch may be repeated after a recycle, so a step must be idempotent.
/// </summary>
public interface IReferencePriceStep
{
    /// <summary>Position among the steps; lower runs first.</summary>
    int Order { get; }

    /// <summary>Works on the variants whose <c>reference_prices</c> rows the job has just written.</summary>
    /// <param name="recomputedVariantIdentifiers">The variants of the batch, in ascending order.</param>
    /// <param name="isFullRun">True when the run recomputes every variant with a summary.</param>
    /// <param name="cancellationToken">Cancels the step.</param>
    Task ExecuteAsync(IReadOnlyCollection<int> recomputedVariantIdentifiers, bool isFullRun, CancellationToken cancellationToken);
}
