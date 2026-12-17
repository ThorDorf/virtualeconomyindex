using System.Diagnostics.CodeAnalysis;

namespace VirtualEconomyIndex.Web;

/// <summary>
/// Marker type for <c>Resources/Shared.resx</c>, the interface text shared by the layout (read through
/// <c>IStringLocalizer&lt;Shared&gt;</c>, which <c>Components/Layout/SharedStringLocalizer.cs</c> provides).
/// </summary>
[SuppressMessage("Naming", "CA1716:Identifiers should not match keywords", Justification = "The name is fixed by task DES-008 and the architecture document; the type is only a resource marker and is never used from Visual Basic.")]
public sealed class Shared
{
}
