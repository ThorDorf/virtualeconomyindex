using System.Globalization;
using Microsoft.Extensions.Configuration;
using VirtualEconomyIndex.Domain.Calculators.MarketplaceProfit;

namespace VirtualEconomyIndex.Data.Fees;

/// <summary>Reads <c>Marketplaces:&lt;Name&gt;:Fees</c> from configuration on every call, so changed settings apply without a restart.</summary>
internal sealed class ConfigurationMarketplaceFeeScheduleProvider : IMarketplaceFeeScheduleProvider
{
    private const string MarketplacesSectionName = "Marketplaces";
    private const string FeesSectionName = "Fees";
    private const string DateFormat = "yyyy-MM-dd";

    private readonly IConfiguration configuration;

    public ConfigurationMarketplaceFeeScheduleProvider(IConfiguration configuration)
    {
        this.configuration = configuration ?? throw new ArgumentNullException(nameof(configuration));
    }

    public MarketplaceFeeSettings Get(string connectorName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(connectorName);

        string prefix = $"{MarketplacesSectionName}:{connectorName}:{FeesSectionName}";
        IConfigurationSection fees = configuration.GetSection(prefix);

        MarketplaceFeeModel feeModel = ReadFeeModel(fees, prefix);
        decimal? buyerFeePercent = ReadPercent(fees, prefix, "BuyerFeePercent");
        decimal? sellerFeePercent = ReadPercent(fees, prefix, "SellerFeePercent");
        decimal? depositFeePercent = ReadPercent(fees, prefix, "DepositFeePercent");
        decimal? withdrawalFeePercent = ReadPercent(fees, prefix, "WithdrawalFeePercent");
        DateOnly? verifiedOn = ReadDate(fees, prefix, "VerifiedOnDate");
        string? sourceUrl = ReadText(fees, "SourceUrl");

        decimal? highestSellerFeePercent = ReadPercent(fees, prefix, "HighestSellerFeePercent") ?? sellerFeePercent;

        bool isConfirmed = verifiedOn.HasValue && sourceUrl is not null;
        MarketplaceFeeSchedule schedule = isConfirmed
            ? new(feeModel, buyerFeePercent, sellerFeePercent, depositFeePercent, withdrawalFeePercent)
            : new(feeModel, null, null, null, null);
        MarketplaceFeeNotes notes = isConfirmed
            ? new(ReadText(fees, "SellerFeeNote"), ReadText(fees, "BuyerFeeNote"), ReadText(fees, "DepositFeeNote"), ReadText(fees, "WithdrawalFeeNote"))
            : MarketplaceFeeNotes.None;
        return new MarketplaceFeeSettings(connectorName, schedule, notes, verifiedOn, sourceUrl, isConfirmed, isConfirmed ? highestSellerFeePercent : null);
    }

    public IReadOnlyList<MarketplaceFeeSettings> GetAll()
    {
        return configuration
            .GetSection(MarketplacesSectionName)
            .GetChildren()
            .Select(section => section.Key)
            .Order(StringComparer.Ordinal)
            .Select(Get)
            .ToList();
    }

    private static string? ReadText(IConfigurationSection fees, string key)
    {
        string? text = fees[key];
        return string.IsNullOrWhiteSpace(text) ? null : text.Trim();
    }

    private static MarketplaceFeeModel ReadFeeModel(IConfigurationSection fees, string prefix)
    {
        string? text = fees["FeeModel"];
        if (string.IsNullOrWhiteSpace(text))
        {
            return MarketplaceFeeModel.Percentage;
        }

        if (!Enum.TryParse(text.Trim(), ignoreCase: false, out MarketplaceFeeModel feeModel) || !Enum.IsDefined(feeModel))
        {
            throw new InvalidOperationException($"The configuration value '{text}' of '{prefix}:FeeModel' is not a fee model (Percentage or SteamExact).");
        }

        return feeModel;
    }

    private static decimal? ReadPercent(IConfigurationSection fees, string prefix, string key)
    {
        string? text = fees[key];
        if (string.IsNullOrWhiteSpace(text))
        {
            return null;
        }

        if (!decimal.TryParse(text.Trim(), NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out decimal percent)
            || percent < 0m
            || percent >= 100m)
        {
            throw new InvalidOperationException($"The configuration value '{text}' of '{prefix}:{key}' is not a percentage from 0 to below 100.");
        }

        return percent;
    }

    private static DateOnly? ReadDate(IConfigurationSection fees, string prefix, string key)
    {
        string? text = fees[key];
        if (string.IsNullOrWhiteSpace(text))
        {
            return null;
        }

        if (!DateOnly.TryParseExact(text.Trim(), DateFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out DateOnly date))
        {
            throw new InvalidOperationException($"The configuration value '{text}' of '{prefix}:{key}' is not a date of the form {DateFormat}.");
        }

        return date;
    }
}
