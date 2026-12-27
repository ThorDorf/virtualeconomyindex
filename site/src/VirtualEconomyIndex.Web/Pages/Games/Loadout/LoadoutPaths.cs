using System.Globalization;
using Microsoft.AspNetCore.WebUtilities;

namespace VirtualEconomyIndex.Web.Pages.Games.Loadout;

public static class LoadoutPaths
{
    public const string BudgetParameter = "budget";

    public static string Section(string gameSlug) => $"/{gameSlug}/loadouts/";

    public static string Of(string gameSlug, string colour) => $"{Section(gameSlug)}{colour}/";

    public static string Of(string gameSlug, string colour, int budget) =>
        QueryHelpers.AddQueryString(Of(gameSlug, colour), BudgetParameter, budget.ToString(CultureInfo.InvariantCulture));
}
