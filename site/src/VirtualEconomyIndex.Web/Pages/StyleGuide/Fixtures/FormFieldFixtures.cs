using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.ViewFeatures;

namespace VirtualEconomyIndex.Web.Pages.StyleGuide.Fixtures;

/// <summary>Static sample data of the FormField style guide entry (convention C5 of the DES task file).</summary>
public static class FormFieldFixtures
{
    /// <summary>The label of the price field.</summary>
    public const string PriceLabel = "Price threshold";

    /// <summary>The help text of the price field.</summary>
    public const string PriceHelp = "In US dollars.";

    /// <summary>The error of the price field (design document section 12.3).</summary>
    public const string PriceError = "Enter a price above 0.";

    /// <summary>The error of the email field (design document section 12.3).</summary>
    public const string EmailError = "Enter an email address, for example name@example.com.";

    /// <summary>The suffix of the percentage field.</summary>
    public const string PercentSuffix = "%";

    /// <summary>A realistic value of the price field.</summary>
    public const decimal PriceValue = 12.50m;

    /// <summary>A realistic address.</summary>
    public const string EmailValue = "name@example.com";

    /// <summary>A realistic web address.</summary>
    public const string UrlValue = "https://example.com/inventory";

    /// <summary>A realistic text value.</summary>
    public const string TextValue = "AK-47 | Redline";

    /// <summary>A label of 60 characters.</summary>
    public const string LongLabel = "Name of the item that the alert should watch, as it is listed";

    /// <summary>A value of 60 characters.</summary>
    public const string LongValue = "AK-47 | Redline (Field-Tested) StatTrak Sample Name Longer a";

    /// <summary>The names of the properties of <see cref="SampleForm"/>, one per case so every field identifier is unique.</summary>
    public static class Properties
    {
        public const string Text = nameof(SampleForm.TextField);
        public const string Email = nameof(SampleForm.EmailField);
        public const string Number = nameof(SampleForm.NumberField);
        public const string Url = nameof(SampleForm.UrlField);
        public const string WithHelp = nameof(SampleForm.WithHelpField);
        public const string WithSuffix = nameof(SampleForm.WithSuffixField);
        public const string Optional = nameof(SampleForm.OptionalField);
        public const string Error = nameof(SampleForm.ErrorField);
        public const string Disabled = nameof(SampleForm.DisabledField);
        public const string Focus = nameof(SampleForm.FocusField);
        public const string LongText = nameof(SampleForm.LongField);
        public const string SummaryPrice = nameof(SampleForm.SummaryPriceField);
        public const string SummaryEmail = nameof(SampleForm.SummaryEmailField);
    }

    /// <summary>The sample model the style guide cases edit.</summary>
    public sealed class SampleForm
    {
        public string? TextField { get; init; } = TextValue;
        public string? EmailField { get; init; } = EmailValue;
        public decimal NumberField { get; init; } = PriceValue;
        public string? UrlField { get; init; } = UrlValue;
        public decimal WithHelpField { get; init; } = PriceValue;
        public decimal WithSuffixField { get; init; } = 5m;
        public string? OptionalField { get; init; }
        public string? ErrorField { get; init; }
        public string? DisabledField { get; init; } = TextValue;
        public string? FocusField { get; init; } = TextValue;
        public string? LongField { get; init; } = LongValue;
        public string? SummaryPriceField { get; init; }
        public string? SummaryEmailField { get; init; } = "name@example";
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
