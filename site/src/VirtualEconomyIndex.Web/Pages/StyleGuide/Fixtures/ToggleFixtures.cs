namespace VirtualEconomyIndex.Web.Pages.StyleGuide.Fixtures;

/// <summary>Static sample data of the Toggle style guide entry (convention C5 of the DES task file).</summary>
public static class ToggleFixtures
{
    /// <summary>The form field name shared by every case.</summary>
    public const string Name = "price-history";

    /// <summary>The label of every case except the long label.</summary>
    public const string Label = "Show price history";

    /// <summary>A realistic label of about one hundred and twenty characters.</summary>
    public const string LongLabel = "Show the price history of every marketplace listing for this item, including listings that have since sold out or been withdrawn";

    /// <summary>A unique identifier per case, so the entry has no duplicate ids.</summary>
    public const string OffIdentifier = "toggle-off";

    public const string OnIdentifier = "toggle-on";

    public const string DisabledOffIdentifier = "toggle-disabled-off";

    public const string DisabledOnIdentifier = "toggle-disabled-on";

    public const string HoverIdentifier = "toggle-hover";

    public const string FocusIdentifier = "toggle-focus";

    public const string LongLabelIdentifier = "toggle-long-label";
}
