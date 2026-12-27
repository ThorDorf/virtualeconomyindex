using System.Globalization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Api.Composition;
using VirtualEconomyIndex.Api.Keys;
using VirtualEconomyIndex.Web.Features.Accounts;
using VirtualEconomyIndex.Web.Pages.Company.FreeData;
using VirtualEconomyIndex.Web.Seo.Metadata;

namespace VirtualEconomyIndex.Web.Pages.Account;

/// <summary><c>/account/api-keys/</c>: the free key of the data interface, one for each account.</summary>
public sealed class DataKeyModel(
    IApiKeyService apiKeyService,
    IOptions<ApiKeyOptions> options,
    IOptions<SeoOptions> seoOptions,
    IConfiguration configuration,
    IStringLocalizer<DataKeyModel> text) : AccountPageModel
{
    public const string ActionField = "action";
    public const string NameField = "name";
    public const string CreateAction = "create";
    public const string ReplaceAction = "replace";
    public const string DeleteAction = "delete";

    /// <summary>The length of <c>api_keys.name</c>.</summary>
    public const int NameMaximumLength = 60;

    /// <summary>An address whose answer is short and interesting: one skin with all its versions.</summary>
    private const string ExamplePath = "/games/cs2/items/ak-47-redline";

    public ApiKeyOptions Limits => options.Value;

    public ApiKeyOverview? Key { get; private set; }

    public string? Name { get; private set; }

    public string BaseAddress => seoOptions.Value.PublicOrigin + ApiRouteGroups.VersionOnePrefix;

    public string Command => $"curl -H \"Authorization: Bearer {Key?.NewKey ?? FreeDataExamples.KeyPlaceholder}\" {BaseAddress}{ExamplePath}";

    protected override string PageTitle => text["Title"].Value;

    protected override string PagePath => AccountPaths.DataKey;

    public static string Number(long number) => number.ToString("N0", CultureInfo.CurrentCulture);

    public async Task<IActionResult> OnGetAsync(CancellationToken cancellationToken)
    {
        if (!IsOn)
        {
            return NotFound();
        }

        Key = await apiKeyService.FindAsync(UserIdentifier!.Value, cancellationToken);
        return Page();
    }

    public async Task<IActionResult> OnPostAsync(
        [FromForm(Name = ActionField)] string? action,
        [FromForm(Name = NameField)] string? name,
        CancellationToken cancellationToken)
    {
        if (!IsOn)
        {
            return NotFound();
        }

        var user = UserIdentifier!.Value;
        Key = await apiKeyService.FindAsync(user, cancellationToken);
        switch (action)
        {
            // Sent twice by an impatient click: the first key stays.
            case CreateAction when Key is null:
                Name = name?.Trim();
                if (string.IsNullOrEmpty(Name) || Name.Length > NameMaximumLength)
                {
                    ModelState.AddModelError(NameField, text["NameMissing"].Value);
                    return Page();
                }

                await apiKeyService.CreateAsync(user, Name, cancellationToken);
                break;
            case ReplaceAction when Key is not null:
                await apiKeyService.CreateAsync(user, Key.Name, cancellationToken);
                break;
            case DeleteAction:
                await apiKeyService.RevokeAsync(user, cancellationToken);
                break;
            case CreateAction or ReplaceAction:
                break;
            default:
                return BadRequest();
        }

        return SeeOther(AccountPaths.DataKey);
    }

    private bool IsOn => configuration.GetValue<bool>(ApiOptions.EnabledKey);
}
