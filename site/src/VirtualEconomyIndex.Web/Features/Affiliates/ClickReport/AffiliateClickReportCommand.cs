using System.Globalization;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Composition.Commands;
using VirtualEconomyIndex.Data.Context;
using VirtualEconomyIndex.Domain.Pricing;

namespace VirtualEconomyIndex.Web.Features.Affiliates.ClickReport;

/// <summary>
/// <c>--report-affiliate-clicks --month yyyy-MM [--marketplace slug]</c>: writes the clicks of a month as CSV to standard output,
/// followed by the marketplaces above <c>Affiliates:ClickReport:OfferThreshold</c>. Problems go to standard error.
/// </summary>
public sealed class AffiliateClickReportCommand(
    AffiliateClickReportQuery query,
    VirtualEconomyIndexDbContext context,
    IOptions<AffiliateClickReportOptions> options) : IHostCommand
{
    public const string CommandName = "report-affiliate-clicks";
    public const int SuccessExitCode = 0;
    public const int UnknownMarketplaceExitCode = 1;
    public const int WrongArgumentsExitCode = 2;

    private const string MonthFlag = "--month";
    private const string MarketplaceFlag = "--marketplace";
    private const string MonthFormat = "yyyy-MM";

    public string Name => CommandName;

    public Task<int> ExecuteAsync(IReadOnlyList<string> arguments, CancellationToken cancellationToken)
    {
        return RunAsync(arguments, Console.Out, Console.Error, cancellationToken);
    }

    public async Task<int> RunAsync(IReadOnlyList<string> arguments, TextWriter output, TextWriter error, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(arguments);
        ArgumentNullException.ThrowIfNull(output);
        ArgumentNullException.ThrowIfNull(error);

        if (!TryParse(arguments, out var month, out var marketplaceSlug))
        {
            await error.WriteLineAsync($"Usage: --{CommandName} {MonthFlag} {MonthFormat} [{MarketplaceFlag} slug]");
            return WrongArgumentsExitCode;
        }

        if (marketplaceSlug is not null && !await context.Set<Marketplace>().AnyAsync(marketplace => marketplace.Slug == marketplaceSlug, cancellationToken))
        {
            await error.WriteLineAsync($"No marketplace has the slug '{marketplaceSlug}'.");
            return UnknownMarketplaceExitCode;
        }

        var marketplaces = await query.GetAsync(month, marketplaceSlug, cancellationToken);
        await WriteAsync(marketplaces, output);
        return SuccessExitCode;
    }

    private async Task WriteAsync(IReadOnlyList<AffiliateClickReportMarketplace> marketplaces, TextWriter output)
    {
        // Every value is a slug, an enumeration name or a country code, so no field needs quotes.
        await output.WriteLineAsync("marketplace,dimension,value,count");
        foreach (var marketplace in marketplaces)
        {
            await WriteRowAsync("total", "clicks", marketplace.Clicks);
            await WriteRowAsync("total", "estimated_visitors", marketplace.EstimatedVisitors);
            foreach (var row in marketplace.Breakdown)
            {
                await WriteRowAsync(row.Dimension, row.Value, row.Clicks);
            }

            Task WriteRowAsync(string dimension, string value, int count) =>
                output.WriteLineAsync(string.Create(CultureInfo.InvariantCulture, $"{marketplace.MarketplaceSlug},{dimension},{value},{count}"));
        }

        var threshold = options.Value.OfferThreshold;
        await output.WriteLineAsync();
        await output.WriteLineAsync(string.Create(CultureInfo.InvariantCulture, $"Marketplaces above {threshold} clicks"));
        await output.WriteLineAsync("marketplace,clicks");
        foreach (var marketplace in marketplaces.Where(marketplace => marketplace.Clicks > threshold))
        {
            await output.WriteLineAsync(string.Create(CultureInfo.InvariantCulture, $"{marketplace.MarketplaceSlug},{marketplace.Clicks}"));
        }
    }

    private static bool TryParse(IReadOnlyList<string> arguments, out DateOnly month, out string? marketplaceSlug)
    {
        month = default;
        marketplaceSlug = null;
        var hasMonth = false;
        for (var position = 0; position < arguments.Count; position += 2)
        {
            var value = position + 1 < arguments.Count ? arguments[position + 1] : null;
            switch (arguments[position])
            {
                case MonthFlag when !hasMonth && DateOnly.TryParseExact(value, MonthFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out month):
                    hasMonth = true;
                    break;
                case MarketplaceFlag when marketplaceSlug is null && !string.IsNullOrWhiteSpace(value):
                    marketplaceSlug = value;
                    break;
                default:
                    return false;
            }
        }

        return hasMonth;
    }
}
