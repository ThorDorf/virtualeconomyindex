using System.Globalization;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Worker.Jobs.ReferencePriceJob;

namespace VirtualEconomyIndex.Worker.Jobs.DataQualityMonitorJob.Checks;

/// <summary>
/// The second outlier rule of decision PROD-4 (<c>ReferencePrice:OutlierFactor</c>) seen from outside: among variants with at least
/// <c>DataQuality:MinimumCurrentAsks</c> current asks (seen within <c>ReferencePrice:MaximumAgeMinutes</c>), the share whose
/// <c>reference_prices.marketplace_count</c> is lower than the number of current asks, above <c>DataQuality:MaximumExcludedAskPercent</c>.
/// </summary>
public sealed class ReferenceOutlierCheck(
    IDataQualityStore store,
    IOptions<DataQualityMonitorJobOptions> options,
    IOptions<ReferencePriceJobOptions> referencePriceOptions) : IDataQualityCheck
{
    public const string Name = nameof(ReferenceOutlierCheck);

    public string CheckName => Name;

    public async Task<IReadOnlyList<DataQualityFinding>> RunAsync(DateTime nowUtc, CancellationToken cancellationToken)
    {
        var settings = options.Value;
        var oldestSeen = nowUtc - TimeSpan.FromMinutes(referencePriceOptions.Value.MaximumAgeMinutes);
        var coverage = await store
            .ReadReferenceAskCoverageAsync(oldestSeen, settings.MinimumCurrentAsks, cancellationToken)
            .ConfigureAwait(false);
        if (coverage.VariantCount <= 0)
        {
            return [];
        }

        var percent = 100m * coverage.ExcludedVariantCount / coverage.VariantCount;
        if (percent <= settings.MaximumExcludedAskPercent)
        {
            return [];
        }

        return
        [
            new DataQualityFinding(
                Name,
                "All variants",
                LogLevel.Warning,
                string.Create(
                    CultureInfo.InvariantCulture,
                    $"{percent:0.##} percent of {coverage.VariantCount} variants with {settings.MinimumCurrentAsks} or more current asks have an ask excluded from the reference price (limit {settings.MaximumExcludedAskPercent:0.##})."),
                percent),
        ];
    }
}
