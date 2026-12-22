#pragma warning disable CA1716 // The namespace name is fixed by the component convention (C1): Components.{Name}.
namespace VirtualEconomyIndex.Web.Components.Select;

/// <summary>The values the Select markup is written from; every value is resolved by <see cref="SelectViewComponent"/>.</summary>
/// <param name="Identifier">The <c>id</c> of the select.</param>
/// <param name="Name">The full field name, written as the <c>name</c> attribute.</param>
/// <param name="Label">The visible label text, without the optional marker.</param>
/// <param name="OptionalMarker">The text "(optional)", or <c>null</c> when the select is required.</param>
/// <param name="Help">The help text, or <c>null</c>.</param>
/// <param name="Error">The first error of the field, or <c>null</c>.</param>
/// <param name="Options">The options, in display order.</param>
/// <param name="Required">Whether the select carries <c>required</c>.</param>
public sealed record SelectViewModel(
    string Identifier,
    string Name,
    string Label,
    string? OptionalMarker,
    string? Help,
    string? Error,
    IReadOnlyList<SelectOptionViewModel> Options,
    bool Required)
{
    /// <summary>The <c>id</c> of the help paragraph.</summary>
    public string HelpIdentifier => Identifier + "-help";

    /// <summary>The <c>id</c> of the error paragraph.</summary>
    public string ErrorIdentifier => Identifier + "-error";

    /// <summary>The value of <c>aria-describedby</c>: only the elements that are present, or <c>null</c> when there are none.</summary>
    public string? DescribedBy
    {
        get
        {
            var identifiers = new List<string>(2);
            if (Help is not null)
            {
                identifiers.Add(HelpIdentifier);
            }

            if (Error is not null)
            {
                identifiers.Add(ErrorIdentifier);
            }

            return identifiers.Count == 0 ? null : string.Join(' ', identifiers);
        }
    }
}
#pragma warning restore CA1716
