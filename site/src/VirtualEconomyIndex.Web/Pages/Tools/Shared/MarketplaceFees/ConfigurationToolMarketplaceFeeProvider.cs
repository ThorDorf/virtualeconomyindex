using System.Globalization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Domain.Calculators.MarketplaceProfit;

namespace VirtualEconomyIndex.Web.Pages.Tools.Shared.MarketplaceFees;

/// <summary>
/// Reads <c>Marketplaces:&lt;Name&gt;</c> from configuration on every call, so a changed setting applies after the next
/// publish (which restarts the application) without a code change. A malformed fee throws <see cref="OptionsValidationException"/>
/// naming the configuration key.
/// </summary>
public sealed class ConfigurationToolMarketplaceFeeProvider(IConfiguration configuration) : IToolMarketplaceFeeProvider
{
    private const string MarketplacesSectionName = "Marketplaces";
    private const string VerifiedOnDateFormat = "yyyy-MM-dd";

    public IReadOnlyList<ToolMarketplaceFee> GetAll()
    {
        var fees = new List<ToolMarketplaceFee>();
        foreach (var marketplaceSection in configuration.GetSection(MarketplacesSectionName).GetChildren())
        {
            var fee = Read(marketplaceSection);
            if (fee is not null)
            {
                fees.Add(fee);
            }
        }

        return fees.OrderBy(fee => fee.Name, StringComparer.OrdinalIgnoreCase).ThenBy(fee => fee.ConfigurationName, StringComparer.Ordinal).ToList();
    }

    public ToolMarketplaceFee? FindBySlug(string slug)
    {
        ArgumentNullException.ThrowIfNull(slug);
        return GetAll().FirstOrDefault(fee => string.Equals(fee.Slug, slug, StringComparison.OrdinalIgnoreCase));
    }

    private ToolMarketplaceFee? Read(IConfigurationSection marketplaceSection)
    {
        var configurationName = marketplaceSection.Key;
        var displayEnabledKey = $"Connectors:{configurationName}:DisplayEnabled";
        var displayEnabledText = configuration[displayEnabledKey];
        if (!string.IsNullOrWhiteSpace(displayEnabledText))
        {
            if (!bool.TryParse(displayEnabledText, out var displayEnabled))
            {
                throw Invalid(displayEnabledKey, displayEnabledText, "must be true or false");
            }

            if (!displayEnabled)
            {
                return null;
            }
        }

        var slug = marketplaceSection["Slug"];
        if (string.IsNullOrWhiteSpace(slug))
        {
            return null;
        }

        var name = marketplaceSection["Name"];
        var feesSection = marketplaceSection.GetSection("Fees");
        var feeModelKey = $"{feesSection.Path}:FeeModel";
        var feeModelText = feesSection["FeeModel"];
        var feeModel = MarketplaceFeeModel.Percentage;
        if (!string.IsNullOrWhiteSpace(feeModelText)
            && (!Enum.TryParse(feeModelText, ignoreCase: false, out feeModel) || !Enum.IsDefined(feeModel)))
        {
            throw Invalid(feeModelKey, feeModelText, "must be Percentage or SteamExact");
        }

        var schedule = new MarketplaceFeeSchedule(
            feeModel,
            ReadPercent(feesSection, "BuyerFeePercent"),
            ReadPercent(feesSection, "SellerFeePercent"),
            ReadPercent(feesSection, "DepositFeePercent"),
            ReadPercent(feesSection, "WithdrawalFeePercent"));

        var verifiedOnKey = $"{feesSection.Path}:VerifiedOnDate";
        var verifiedOnText = feesSection["VerifiedOnDate"];
        DateOnly? verifiedOn = null;
        if (!string.IsNullOrWhiteSpace(verifiedOnText))
        {
            if (!DateOnly.TryParseExact(verifiedOnText, VerifiedOnDateFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsed))
            {
                throw Invalid(verifiedOnKey, verifiedOnText, $"must be a date written {VerifiedOnDateFormat}");
            }

            verifiedOn = parsed;
        }

        var sourceUrl = feesSection["SourceUrl"];
        sourceUrl = string.IsNullOrWhiteSpace(sourceUrl) ? null : sourceUrl.Trim();
        var isConfirmed = verifiedOn is not null && sourceUrl is not null;

        return new ToolMarketplaceFee(
            configurationName,
            string.IsNullOrWhiteSpace(name) ? configurationName : name.Trim(),
            slug.Trim(),
            isConfirmed ? schedule : new MarketplaceFeeSchedule(feeModel, null, null, null, null),
            verifiedOn,
            sourceUrl,
            isConfirmed);
    }

    private static decimal? ReadPercent(IConfigurationSection feesSection, string keyName)
    {
        var text = feesSection[keyName];
        if (string.IsNullOrWhiteSpace(text))
        {
            return null;
        }

        var key = $"{feesSection.Path}:{keyName}";
        if (!decimal.TryParse(text, NumberStyles.Number, CultureInfo.InvariantCulture, out var percent))
        {
            throw Invalid(key, text, "must be a number");
        }

        if (percent < 0m || percent >= 100m)
        {
            throw Invalid(key, text, "must be from 0 to below 100");
        }

        return percent;
    }

    private static OptionsValidationException Invalid(string key, string value, string rule) =>
        new(
            nameof(ToolMarketplaceFee),
            typeof(ToolMarketplaceFee),
            [$"Configuration key '{key}' has the value '{value}', which {rule}."]);
}
