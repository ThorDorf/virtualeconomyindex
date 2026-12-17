using System.Diagnostics.CodeAnalysis;

namespace VirtualEconomyIndex.Web;

/// <summary>Marker type for <c>Resources/Shared.resx</c>, the interface text shared by the layout (read through <c>IStringLocalizer&lt;Shared&gt;</c>).</summary>
/// <remarks>
/// Declared as a record on purpose. The SDK links a resource file to a C# file of the same name in the same folder and
/// then names the embedded resource after the first type the build's simple parser finds in that file. That parser
/// does not recognise records, so the resource keeps its folder-based name <c>VirtualEconomyIndex.Web.Resources.Shared</c>,
/// which is the name <c>IStringLocalizer&lt;Shared&gt;</c> looks for (resources path <c>Resources</c>). Declared the
/// other way, the resource would be named <c>VirtualEconomyIndex.Web.Shared</c> and every lookup would return its key.
/// <c>LayoutRenderingTests</c> fails if this breaks.
/// </remarks>
[SuppressMessage("Naming", "CA1716:Identifiers should not match keywords", Justification = "The name is fixed by task DES-008 and the architecture document; the type is only a resource marker and is never used from Visual Basic.")]
public sealed record Shared;
