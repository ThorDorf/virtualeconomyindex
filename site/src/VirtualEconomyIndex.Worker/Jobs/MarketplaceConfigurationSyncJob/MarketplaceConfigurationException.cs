namespace VirtualEconomyIndex.Worker.Jobs.MarketplaceConfigurationSyncJob;

/// <summary>A configuration error that stops the application (task ING-015, step 5). It names the offending configuration key.</summary>
internal sealed class MarketplaceConfigurationException : Exception
{
    public MarketplaceConfigurationException(string configurationKey, string reason)
        : base($"Configuration key '{configurationKey}': {reason}")
    {
        ConfigurationKey = configurationKey;
    }

    /// <summary>The key, for example <c>Marketplaces:Skinport:Slug</c>.</summary>
    public string ConfigurationKey { get; }
}
