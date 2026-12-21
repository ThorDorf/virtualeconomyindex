using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.ViewFeatures;

namespace VirtualEconomyIndex.Web.Pages.StyleGuide.Fixtures;

/// <summary>Static sample data of the Select style guide entry (convention C5 of the DES task file).</summary>
public static class SelectFixtures
{
    /// <summary>The label of every case except the long option case.</summary>
    public const string Label = "Marketplace";

    /// <summary>The help text of the help case.</summary>
    public const string Help = "Prices are shown in US dollars.";

    /// <summary>The error of the error case.</summary>
    public const string Error = "Choose a marketplace from the list.";

    /// <summary>The value chosen in the selected case.</summary>
    public const string SelectedValue = "white-market";

    /// <summary>A marketplace name of about sixty characters, the longest realistic option.</summary>
    public const string LongOptionText = "Steam Community Market, prices including the seller fee in US dollars";

    /// <summary>The value of the long option.</summary>
    public const string LongOptionValue = "steam-community-market-including-seller-fee";

    /// <summary>The options of every case except the long option case.</summary>
    public static IReadOnlyList<SelectListItem> Options { get; } =
    [
        new SelectListItem("Skinport", "skinport"),
        new SelectListItem("White.market", SelectedValue),
        new SelectListItem("Steam Community Market", "steam-community-market"),
    ];

    /// <summary>The options of the long option case.</summary>
    public static IReadOnlyList<SelectListItem> LongOptions { get; } =
    [
        new SelectListItem("Skinport", "skinport"),
        new SelectListItem(LongOptionText, LongOptionValue),
    ];

    /// <summary>The names of the properties of <see cref="SampleForm"/>, one per case so every field identifier is unique.</summary>
    public static class Properties
    {
        public const string Default = nameof(SampleForm.DefaultField);
        public const string Selected = nameof(SampleForm.SelectedField);
        public const string WithHelp = nameof(SampleForm.WithHelpField);
        public const string Error = nameof(SampleForm.ErrorField);
        public const string Disabled = nameof(SampleForm.DisabledField);
        public const string Focus = nameof(SampleForm.FocusField);
        public const string Hover = nameof(SampleForm.HoverField);
        public const string LongOption = nameof(SampleForm.LongOptionField);
    }

    /// <summary>The sample model the style guide cases edit.</summary>
    public sealed class SampleForm
    {
        public string? DefaultField { get; init; }
        public string? SelectedField { get; init; } = SelectedValue;
        public string? WithHelpField { get; init; } = "skinport";
        public string? ErrorField { get; init; }
        public string? DisabledField { get; init; } = "skinport";
        public string? FocusField { get; init; } = "skinport";
        public string? HoverField { get; init; } = "skinport";
        public string? LongOptionField { get; init; } = LongOptionValue;
    }

    /// <summary>The sample model value.</summary>
    public static SampleForm Form { get; } = new();

    /// <summary>Builds the model expression of one property of <see cref="Form"/>.</summary>
    public static ModelExpression Expression(IModelMetadataProvider metadataProvider, string propertyName)
    {
        ArgumentNullException.ThrowIfNull(metadataProvider);
        var explorer = metadataProvider.GetModelExplorerForType(typeof(SampleForm), Form).GetExplorerForProperty(propertyName)
            ?? throw new ArgumentException($"{propertyName} is not a property of the sample form.", nameof(propertyName));
        return new ModelExpression(propertyName, explorer);
    }
}
