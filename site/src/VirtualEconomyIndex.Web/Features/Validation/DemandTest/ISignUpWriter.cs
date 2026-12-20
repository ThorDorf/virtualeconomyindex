namespace VirtualEconomyIndex.Web.Features.Validation.DemandTest;

/// <summary>Stores sign-ups in <c>validation_sign_ups</c>.</summary>
public interface ISignUpWriter
{
    /// <summary>Inserts the sign-up; returns false, and changes nothing, when the address already signed up for the experiment.</summary>
    Task<bool> InsertAsync(SignUpRequest request, DateTime createdAtUtc, DateTime deleteAfterUtc, CancellationToken cancellationToken);
}
