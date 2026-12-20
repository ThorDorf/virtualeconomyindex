namespace VirtualEconomyIndex.Web.Features.Validation.DemandTest;

/// <summary>The values one demand-test form is written from.</summary>
public sealed record DemandTestFormModel(
    string ExperimentKey,
    string ArmKey,
    string PageType,
    string NotBuiltLabel,
    string Title,
    string Sentence,
    string EmailLabel,
    string ChoicesLegend,
    IReadOnlyList<DemandTestChoiceModel> Choices,
    string HoneypotLabel,
    string ButtonText,
    string FixedSentence);

/// <summary>One optional tick box of a demand-test form.</summary>
public sealed record DemandTestChoiceModel(string Key, string Label);
