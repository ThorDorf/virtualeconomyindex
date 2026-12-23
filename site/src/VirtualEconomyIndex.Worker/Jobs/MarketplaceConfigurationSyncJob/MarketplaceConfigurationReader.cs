using System.Globalization;
using Microsoft.Extensions.Configuration;
using VirtualEconomyIndex.Domain.Pricing;

namespace VirtualEconomyIndex.Worker.Jobs.MarketplaceConfigurationSyncJob;

/// <summary>
/// Reads the marketplace and index definitions from configuration and checks everything that needs no database: a
/// <c>Marketplaces</c> section needs its <c>Connectors</c> section, a known <c>MarketplaceType</c>, unique slugs and values that fit the
/// columns. Any error throws <see cref="MarketplaceConfigurationException"/> naming the key.
/// </summary>
internal static class MarketplaceConfigurationReader
{
    public const string MarketplacesSectionName = "Marketplaces";
    public const string ConnectorsSectionName = "Connectors";
    public const string IndexDefinitionsSectionName = "Indexes:Definitions";
    public const string DirectValueWeighting = "DirectValue";
    public const string DefaultQuoteCurrencyCode = "USD";

    /// <summary>The value of <c>BaseValue</c> when the key is absent (architecture section 8: base 1000; PROD-3).</summary>
    public const decimal DefaultBaseValue = 1000m;

    private const int ConnectorNameLength = 50;
    private const int MarketplaceSlugLength = 80;
    private const int MarketplaceNameLength = 100;
    private const int WebsiteUrlLength = 255;
    private const int IndexKeyLength = 80;
    private const int IndexNameLength = 100;
    private const string DateFormat = "yyyy-MM-dd";

    public static IReadOnlyList<MarketplaceDefinition> ReadMarketplaces(IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(configuration);

        var definitions = new List<MarketplaceDefinition>();
        var slugOwners = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var section in configuration.GetSection(MarketplacesSectionName).GetChildren().OrderBy(child => child.Key, StringComparer.Ordinal))
        {
            var key = $"{MarketplacesSectionName}:{section.Key}";
            var connectorsKey = $"{ConnectorsSectionName}:{section.Key}";
            var connectorSection = configuration.GetSection(connectorsKey);
            if (!connectorSection.Exists())
            {
                throw new MarketplaceConfigurationException(key, $"the section '{connectorsKey}' does not exist.");
            }

            if (section.Key.Length > ConnectorNameLength)
            {
                throw new MarketplaceConfigurationException(key, $"the connector name is longer than {ConnectorNameLength} characters.");
            }

            var name = ReadRequiredText(section, key, "Name", MarketplaceNameLength);
            var slug = ReadRequiredText(section, key, "Slug", MarketplaceSlugLength);
            var websiteUrl = ReadRequiredText(section, key, "WebsiteUrl", WebsiteUrlLength);
            var typeText = ReadRequiredText(section, key, "MarketplaceType", int.MaxValue);
            if (!Enum.TryParse<MarketplaceType>(typeText, ignoreCase: false, out var marketplaceType) || !Enum.IsDefined(marketplaceType))
            {
                throw new MarketplaceConfigurationException($"{key}:MarketplaceType", $"'{typeText}' is not a marketplace type.");
            }

            var currencyCode = section["QuoteCurrencyCode"]?.Trim();
            if (string.IsNullOrEmpty(currencyCode))
            {
                currencyCode = DefaultQuoteCurrencyCode;
            }

            if (slugOwners.TryGetValue(slug, out var firstOwner))
            {
                throw new MarketplaceConfigurationException($"{key}:Slug", $"the slug '{slug}' is already used by '{firstOwner}'.");
            }

            slugOwners[slug] = key;
            definitions.Add(new MarketplaceDefinition(
                section.Key,
                name,
                slug,
                websiteUrl,
                marketplaceType,
                currencyCode,
                ReadBoolean(connectorSection, connectorsKey, "Enabled", defaultValue: false),
                ReadBoolean(connectorSection, connectorsKey, "DisplayEnabled", defaultValue: true),
                ReadBoolean(connectorSection, connectorsKey, "IncludeInReferencePrice", defaultValue: true),
                ReadBoolean(connectorSection, connectorsKey, "RequiresReferencePrice", defaultValue: false)));
        }

        return definitions;
    }

    public static IReadOnlyList<IndexDefinition> ReadIndexes(IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(configuration);

        var definitions = new List<IndexDefinition>();
        foreach (var section in configuration.GetSection(IndexDefinitionsSectionName).GetChildren().OrderBy(child => child.Key, StringComparer.Ordinal))
        {
            var key = $"{IndexDefinitionsSectionName}:{section.Key}";
            if (section.Key.Length > IndexKeyLength)
            {
                throw new MarketplaceConfigurationException(key, $"the index slug is longer than {IndexKeyLength} characters.");
            }

            var name = ReadRequiredText(section, key, "Name", IndexNameLength);
            var gameSlug = section["GameSlug"]?.Trim();
            var isDirectValue = string.Equals(section["Weighting"]?.Trim(), DirectValueWeighting, StringComparison.OrdinalIgnoreCase);
            definitions.Add(new IndexDefinition(
                section.Key,
                name,
                string.IsNullOrEmpty(gameSlug) ? null : gameSlug,
                isDirectValue,
                ReadBaseValue(section, key),
                ReadBaseDate(section, key)));
        }

        return definitions;
    }

    private static string ReadRequiredText(IConfigurationSection section, string key, string valueName, int maximumLength)
    {
        var text = section[valueName]?.Trim();
        if (string.IsNullOrEmpty(text))
        {
            throw new MarketplaceConfigurationException($"{key}:{valueName}", "a value is required.");
        }

        if (text.Length > maximumLength)
        {
            throw new MarketplaceConfigurationException($"{key}:{valueName}", $"the value is longer than {maximumLength} characters.");
        }

        return text;
    }

    private static bool ReadBoolean(IConfigurationSection section, string key, string valueName, bool defaultValue)
    {
        var text = section[valueName]?.Trim();
        if (string.IsNullOrEmpty(text))
        {
            return defaultValue;
        }

        if (!bool.TryParse(text, out var value))
        {
            throw new MarketplaceConfigurationException($"{key}:{valueName}", $"'{text}' is not true or false.");
        }

        return value;
    }

    private static decimal ReadBaseValue(IConfigurationSection section, string key)
    {
        var text = section["BaseValue"]?.Trim();
        if (string.IsNullOrEmpty(text))
        {
            return DefaultBaseValue;
        }

        if (!decimal.TryParse(text, NumberStyles.Number, CultureInfo.InvariantCulture, out var value) || value < 0m)
        {
            throw new MarketplaceConfigurationException($"{key}:BaseValue", $"'{text}' is not a number of zero or more.");
        }

        return value;
    }

    private static DateOnly? ReadBaseDate(IConfigurationSection section, string key)
    {
        var text = section["BaseDateUtc"]?.Trim();
        if (string.IsNullOrEmpty(text))
        {
            return null;
        }

        if (!DateOnly.TryParseExact(text, DateFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out var value))
        {
            throw new MarketplaceConfigurationException($"{key}:BaseDateUtc", $"'{text}' is not a date in the form {DateFormat}.");
        }

        return value;
    }
}
