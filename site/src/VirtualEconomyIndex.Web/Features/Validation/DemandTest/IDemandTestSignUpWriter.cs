namespace VirtualEconomyIndex.Web.Features.Validation.DemandTest;

public interface IDemandTestSignUpWriter
{
    /// <summary>Inserts the sign-up; returns false, adding no row, when the address already signed up for the experiment.</summary>
    Task<bool> TryInsertAsync(DemandTestSignUpRecord record, CancellationToken cancellationToken);
}

/// <summary>The values of one row of <c>validation_sign_ups</c>.</summary>
public sealed record DemandTestSignUpRecord(
    string ExperimentKey,
    string ArmKey,
    string NormalizedEmail,
    string? ChoiceKeys,
    string PageType,
    DateTime CreatedAtUtc,
    DateTime DeleteAfterUtc);
