using System.Globalization;

namespace VirtualEconomyIndex.Worker.Jobs.IndexStateEvaluationJob.Steps;

/// <summary>The position <c>{PageType}:{LastIdentifier}</c> of the batched steps 200 and 900.</summary>
internal sealed record StepPosition(string PageType, int LastIdentifier)
{
    public static StepPosition? Parse(string? position)
    {
        if (string.IsNullOrEmpty(position))
        {
            return null;
        }

        var separator = position.LastIndexOf(':');
        return separator > 0 && int.TryParse(position[(separator + 1)..], NumberStyles.Integer, CultureInfo.InvariantCulture, out var last)
            ? new StepPosition(position[..separator], last)
            : null;
    }

    public override string ToString() => string.Create(CultureInfo.InvariantCulture, $"{PageType}:{LastIdentifier}");

    /// <summary>The position after a batch: the same type from the last identifier, or the next type from the start, or null.</summary>
    public static string? Next(IReadOnlyList<string> pageTypes, string pageType, int lastIdentifier, bool typeFinished)
    {
        ArgumentNullException.ThrowIfNull(pageTypes);
        if (!typeFinished)
        {
            return new StepPosition(pageType, lastIdentifier).ToString();
        }

        var index = -1;
        for (var candidate = 0; candidate < pageTypes.Count; candidate++)
        {
            if (string.Equals(pageTypes[candidate], pageType, StringComparison.Ordinal))
            {
                index = candidate;
            }
        }

        return index + 1 < pageTypes.Count ? new StepPosition(pageTypes[index + 1], 0).ToString() : null;
    }
}
