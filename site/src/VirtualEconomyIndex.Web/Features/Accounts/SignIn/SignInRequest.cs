namespace VirtualEconomyIndex.Web.Features.Accounts.SignIn;

/// <summary>A sign-in link that this browser asked for.</summary>
/// <param name="Address">Where the link went.</param>
/// <param name="ReturnPath">What it leads to.</param>
/// <param name="ShowsAddress">False when the address was taken from an old link: whoever holds that link did not type it.</param>
public sealed record SignInRequest(string Address, string ReturnPath, bool ShowsAddress);
