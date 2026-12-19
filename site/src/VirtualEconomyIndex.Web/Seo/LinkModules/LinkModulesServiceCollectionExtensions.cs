namespace VirtualEconomyIndex.Web.Seo.LinkModules;

public static class LinkModulesServiceCollectionExtensions
{
    public static IServiceCollection AddSeoLinkModules(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services
            .AddOptions<LinkModuleOptions>()
            .Bind(configuration.GetSection(LinkModuleOptions.SectionName))
            .Configure(options => ReadMaximums(options, configuration.GetSection(LinkModuleOptions.SectionName + ":Maximums")))
            .ValidateDataAnnotations()
            .ValidateOnStart();
        services.AddSingleton<AnchorTextRules>();
        services.AddSingleton<ILinkModuleBuilder, LinkModuleBuilder>();
        services.AddSingleton<GlossaryLinkPlanner>();
        return services;
    }

    /// <summary>
    /// The configuration system reads the colon in a key such as <c>Item:SameCollection</c> as a nesting level, so the
    /// dictionary binder cannot read it. The leaves of the section are read instead, keeping their full path as the key.
    /// </summary>
    private static void ReadMaximums(LinkModuleOptions options, IConfigurationSection section)
    {
        options.Maximums.Clear();
        foreach (KeyValuePair<string, string?> leaf in section.AsEnumerable(true))
        {
            if (leaf.Value is not null && int.TryParse(leaf.Value, System.Globalization.CultureInfo.InvariantCulture, out int maximum))
            {
                options.Maximums[leaf.Key] = maximum;
            }
        }
    }
}
