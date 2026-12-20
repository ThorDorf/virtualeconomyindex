namespace VirtualEconomyIndex.Web.Features.Validation.DemandTest;

/// <summary>The live experiments of one slot.</summary>
public sealed record ValidationSlotViewModel(IReadOnlyList<ValidationSlotExperimentModel> Experiments);

/// <summary>One live experiment: the attributes <c>validation.js</c> reads and one form per arm.</summary>
public sealed record ValidationSlotExperimentModel(
    string ExperimentKey,
    string ArmsAttribute,
    string ArmRule,
    IReadOnlyList<DemandTestFormModel> ArmForms,
    DemandTestFormModel? DefaultForm);
