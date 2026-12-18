using Microsoft.AspNetCore.Mvc.Razor;
using Microsoft.AspNetCore.Razor.Hosting;
using Microsoft.Extensions.DependencyInjection;
using VirtualEconomyIndex.Web.Components.Formatting;
using VirtualEconomyIndex.Web.Tests.StyleGuide;

// Test-only compiled Razor item (the test project is not a Razor project, so the class is written by hand in the shape
// the Razor compiler produces). Found only when StyleGuideApplicationFactory adds this assembly as an application part.
[assembly: RazorCompiledItem(typeof(StyleGuideProbeExample), "mvc.1.0.view", StyleGuideProbeExample.ViewPath)]

namespace VirtualEconomyIndex.Web.Tests.StyleGuide;

/// <summary>An example at <c>/Pages/StyleGuide/Examples/_Probe.cshtml</c> with one case that prints the display clock.</summary>
public sealed class StyleGuideProbeExample : RazorPage<object>
{
    public const string ViewPath = "/Pages/StyleGuide/Examples/_Probe.cshtml";

    public override Task ExecuteAsync()
    {
        var clock = Context.RequestServices.GetRequiredService<IDisplayClock>();
        WriteLiteral("<section class=\"style-guide-case\" data-style-guide-case=\"probe--clock\"><h3>Clock</h3>"
            + "<div class=\"style-guide-case__stage\"><p data-test=\"clock\">"
            + clock.UtcNow.ToString("yyyy-MM-ddTHH:mm:ssK", System.Globalization.CultureInfo.InvariantCulture)
            + "</p></div></section>");
        return Task.CompletedTask;
    }
}
