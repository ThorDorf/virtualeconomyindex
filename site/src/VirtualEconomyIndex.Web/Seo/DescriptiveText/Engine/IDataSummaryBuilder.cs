namespace VirtualEconomyIndex.Web.Seo.DescriptiveText.Engine;

/// <summary>Assembles a "Data summary" from every registered <see cref="ISentenceFamily{TFacts}"/>.</summary>
/// <typeparam name="TFacts">The facts of one page type.</typeparam>
public interface IDataSummaryBuilder<in TFacts>
{
    /// <summary>
    /// Takes the families in <see cref="ISentenceFamily{TFacts}.Order"/>, keeps those that apply, renders the phrasing
    /// chosen for <paramref name="pageIdentifier"/>, drops sentences with a missing value and stops at
    /// <paramref name="maximumSentences"/>.
    /// </summary>
    DataSummary Build(long pageIdentifier, TFacts facts, int minimumSentences, int maximumSentences);
}
