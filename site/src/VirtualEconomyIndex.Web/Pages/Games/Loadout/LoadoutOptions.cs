using System.ComponentModel.DataAnnotations;

namespace VirtualEconomyIndex.Web.Pages.Games.Loadout;

/// <summary>The <c>Loadout</c> configuration section (<c>Configuration/Web.Loadout.json</c>).</summary>
public sealed class LoadoutOptions
{
    public const string SectionName = "Loadout";

    [Required]
    public string GameSlug { get; set; } = string.Empty;

    [Range(1, 20)]
    public int MinimumMarketplaceCount { get; set; } = 2;

    [Range(1, 720)]
    public int MaximumPriceAgeHours { get; set; } = 48;

    /// <summary>The versions a loadout may use. Worn ones are left out, because the picture does not show the wear.</summary>
    [MinLength(1)]
    public List<string> VariantSlugs { get; } = [];

    /// <summary>In the order of the band. The style sheet knows each by its name.</summary>
    [MinLength(1)]
    public List<string> Colours { get; } = [];

    [Required]
    public string DefaultColour { get; set; } = string.Empty;

    /// <summary>The stops of the slider in United States dollars, lowest first.</summary>
    [MinLength(1)]
    public List<int> Budgets { get; } = [];

    [Range(1, int.MaxValue)]
    public int DefaultBudget { get; set; }

    /// <summary>The budgets in the list below the stage; each is a stop of the slider.</summary>
    public List<int> ListedBudgets { get; } = [];

    /// <summary>What a skin entirely in the colour is worth to the choice, next to the weights of the slots.</summary>
    [Range(0, 100)]
    public double MatchWeight { get; set; }

    /// <summary>What each dollar for a plain dark skin costs the choice; one stands in where no skin has the colour.</summary>
    [Range(0, 100)]
    public double PlainSkinPriceWeight { get; set; }

    /// <summary>Into how many equal parts a budget is divided while the skins are chosen.</summary>
    [Range(50, 5000)]
    public int BudgetSteps { get; set; }

    /// <summary>What a loadout consists of, in the order of the page.</summary>
    [MinLength(1)]
    public List<LoadoutSlotOptions> Slots { get; } = [];
}
