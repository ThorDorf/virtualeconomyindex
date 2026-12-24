using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Context;
using VirtualEconomyIndex.Data.Identity;
using VirtualEconomyIndex.Domain.Pricing;
using VirtualEconomyIndex.Notifications.Delivery;
using VirtualEconomyIndex.Web.Features.Accounts.Alerts;
using VirtualEconomyIndex.Web.Features.Accounts.SavedWatchlist;
using VirtualEconomyIndex.Web.Features.Accounts.Scene;
using VirtualEconomyIndex.Web.Features.Accounts.SignIn;
using VirtualEconomyIndex.Web.Features.Accounts.Visits;

namespace VirtualEconomyIndex.Web.Features.Accounts;

public static class AccountsServiceCollectionExtensions
{
    /// <summary>
    /// The session cookie. Its path keeps it away from the public pages, so those stay the same for every visitor (decision
    /// HOST-2).
    /// </summary>
    public const string SessionCookieName = "__Secure-virtualeconomyindex-session";

    /// <summary>Sign-in by email link with ASP.NET Core Identity cookies, and the price alerts of an account.</summary>
    public static IServiceCollection AddAccounts(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        AddValidated<AccountsOptions>(services, configuration, AccountsOptions.SectionName);
        AddValidated<AlertsOptions>(services, configuration, AlertsOptions.SectionName);
        AddValidated<FreePlanOptions>(services, configuration, FreePlanOptions.SectionName);

        services
            .AddIdentityCore<ApplicationUser>(options =>
            {
                options.User.RequireUniqueEmail = true;

                // The user name is the address, and an address may hold any character.
                options.User.AllowedUserNameCharacters = string.Empty;
            })
            .AddSignInManager();
        services.TryAddScoped<IUserStore<ApplicationUser>, UserOnlyStore<ApplicationUser, VirtualEconomyIndexDbContext, long, IdentityUserClaim<long>, ApplicationUserLogin, IdentityUserToken<long>>>();

        services.Configure<AuthenticationOptions>(options => options.DefaultScheme = IdentityConstants.ApplicationScheme);
        services.AddAuthentication().AddCookie(IdentityConstants.ApplicationScheme);
        services
            .AddOptions<CookieAuthenticationOptions>(IdentityConstants.ApplicationScheme)
            .Configure<IOptions<AccountsOptions>>((cookie, accounts) =>
            {
                cookie.Cookie.Name = SessionCookieName;
                cookie.Cookie.Path = "/account";
                cookie.Cookie.HttpOnly = true;
                cookie.Cookie.SecurePolicy = CookieSecurePolicy.Always;
                cookie.Cookie.SameSite = SameSiteMode.Lax;
                cookie.Cookie.IsEssential = true;
                cookie.ExpireTimeSpan = TimeSpan.FromDays(accounts.Value.SessionDays);
                cookie.SlidingExpiration = true;
                cookie.Events.OnValidatePrincipal = SecurityStampValidator.ValidatePrincipalAsync;
            });
        services
            .AddOptions<SecurityStampValidatorOptions>()
            .Configure<IOptions<AccountsOptions>>((stamp, accounts) => stamp.ValidationInterval = TimeSpan.FromMinutes(accounts.Value.SecurityStampCheckMinutes));

        services.TryAddSingleton<IPriceTextFormatter, PriceTextFormatter>();
        services.TryAddSingleton<AlertText>();
        services.TryAddScoped<IMagicLinkService, MagicLinkService>();
        services.TryAddScoped<IAlertService, AlertService>();
        services.TryAddScoped<AlertGraphReader>();
        services.TryAddScoped<AccountSceneBuilder>();
        services.TryAddScoped<AccountVisitService>();
        services.TryAddScoped<SignInLinkSender>();
        services.TryAddSingleton<SignInRequestCookie>();
        services.TryAddSingleton<EmailGround>();
        services.TryAddSingleton<IEmailGround>(provider => provider.GetRequiredService<EmailGround>());
        services.TryAddScoped<ISavedWatchlistService, SavedWatchlistService>();
        return services;
    }

    private static void AddValidated<TOptions>(IServiceCollection services, IConfiguration configuration, string sectionName)
        where TOptions : class => services
            .AddOptions<TOptions>()
            .Bind(configuration.GetSection(sectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();
}
