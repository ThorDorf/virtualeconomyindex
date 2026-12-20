namespace VirtualEconomyIndex.Web.Features.Validation.DemandTest;

/// <summary>The experiments one slot renders; never empty (an empty slot renders nothing).</summary>
public sealed record ValidationSlotViewModel(IReadOnlyList<SlotExperimentViewModel> Experiments);

/// <summary>One experiment inside a slot, in the format <c>validation.js</c> reads (task VAL-004).</summary>
/// <param name="ExperimentKey">The experiment key.</param>
/// <param name="ArmsAttribute">The value of <c>data-validation-arms</c>: <c>name:weight,name:weight</c>.</param>
/// <param name="Rule">The value of <c>data-validation-rule</c>: <c>week</c> or <c>random</c>.</param>
/// <param name="Arms">One form per arm.</param>
public sealed record SlotExperimentViewModel(string ExperimentKey, string ArmsAttribute, string Rule, IReadOnlyList<SlotArmViewModel> Arms);

/// <summary>One arm: its form, and whether it is the arm shown as ordinary HTML without script.</summary>
public sealed record SlotArmViewModel(string ArmKey, bool IsDefault, DemandTestFormModel Form);
