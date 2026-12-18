namespace VirtualEconomyIndex.Web.Seo.DescriptiveText.Engine;

/// <summary>
/// One family of data-summary sentences (playbook section 3.4): a condition on the facts, the token values, and at
/// least four phrasings kept in the resource file of <see cref="ResourceType"/>.
/// </summary>
/// <typeparam name="TFacts">The facts of one page type.</typeparam>
public interface ISentenceFamily<in TFacts>
{
    /// <summary>The stable name of the family; it is part of the phrasing hash, so changing it rewords every page.</summary>
    string Key { get; }

    /// <summary>The position of the family's sentence in the summary, ascending.</summary>
    int Order { get; }

    /// <summary>The type whose resource file holds the phrasings.</summary>
    Type ResourceType { get; }

    /// <summary>The resource keys of the phrasings; at least four.</summary>
    IReadOnlyList<string> PhrasingResourceKeys { get; }

    /// <summary>Whether the family's condition holds and every number its sentence needs exists.</summary>
    bool Applies(TFacts facts);

    /// <summary>Token name to formatted value.</summary>
    IReadOnlyDictionary<string, string> GetValues(TFacts facts);
}
