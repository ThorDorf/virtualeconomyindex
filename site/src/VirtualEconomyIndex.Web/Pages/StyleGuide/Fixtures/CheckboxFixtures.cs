namespace VirtualEconomyIndex.Web.Pages.StyleGuide.Fixtures;

/// <summary>Static sample data of the Checkbox style guide entry (convention C5 of the DES task file).</summary>
public static class CheckboxFixtures
{
    /// <summary>The form field name shared by every case.</summary>
    public const string Name = "alert-options";

    /// <summary>The label of most cases.</summary>
    public const string Label = "Email me when the price changes";

    /// <summary>A realistic label of about sixty characters, the longest content the label has to hold.</summary>
    public const string LongLabel = "Include Desert Eagle | Printstream (Field-Tested) listing";

    /// <summary>The error text of the error case.</summary>
    public const string ErrorMessage = "Tick this box to receive price alerts.";

    /// <summary>The legend of the group case.</summary>
    public const string GroupLegend = "Show these price changes";

    /// <summary>The labels of the four boxes of the group case.</summary>
    public static readonly string[] GroupLabels =
    [
        "Price rises",
        "Price falls",
        "New listings",
        "Listings sold out",
    ];

    /// <summary>A unique identifier per case, so the entry has no duplicate ids.</summary>
    public const string UncheckedIdentifier = "checkbox-unchecked";

    public const string CheckedIdentifier = "checkbox-checked";

    public const string DisabledIdentifier = "checkbox-disabled";

    public const string DisabledCheckedIdentifier = "checkbox-disabled-checked";

    public const string ErrorIdentifier = "checkbox-error";

    public const string FocusIdentifier = "checkbox-focus";

    public const string HoverIdentifier = "checkbox-hover";

    public const string LongLabelIdentifier = "checkbox-long-label";

    /// <summary>The identifiers of the four boxes of the group case; the first is checked.</summary>
    public static readonly string[] GroupIdentifiers =
    [
        "checkbox-group-rises",
        "checkbox-group-falls",
        "checkbox-group-new",
        "checkbox-group-sold",
    ];
}
