namespace VirtualEconomyIndex.Web.Tests.Components.NavigationDrawer;

/// <summary>The fixed sizes and the behaviour contracts of <c>navigation-drawer.css</c> and <c>header-menu.js</c>.</summary>
public sealed class NavigationDrawerStyleTests
{
    [Fact]
    public void The_drawer_is_320_pixels_wide_and_full_width_below_22_5_rem_with_the_dialog_layer_and_backdrop()
    {
        var css = File.ReadAllText(FindFile("Styles/components/navigation-drawer.css"));

        Assert.Contains("width: 320px;", css, StringComparison.Ordinal);
        Assert.Contains("@media (max-width: 22.5rem)", css, StringComparison.Ordinal);
        Assert.Contains("z-index: var(--layer-dialog);", css, StringComparison.Ordinal);
        Assert.Contains("rgb(0 0 0 / 0.6)", css, StringComparison.Ordinal);
        Assert.Contains("transform var(--duration-base)", css, StringComparison.Ordinal);
        Assert.Contains("[data-header-hidden] .site-header", css, StringComparison.Ordinal);
        Assert.Contains("translateY(-100%)", css, StringComparison.Ordinal);
    }

    [Fact]
    public void The_script_is_an_enhancement_of_the_menu_button_and_the_native_dialog()
    {
        var script = File.ReadAllText(FindFile("wwwroot/scripts/header-menu.js"));

        Assert.StartsWith("/* size-budget-bytes: 1536 */", script, StringComparison.Ordinal);
        Assert.Contains("[data-enhance=\"header-menu\"]", script, StringComparison.Ordinal);
        Assert.Contains("showModal()", script, StringComparison.Ordinal);
        Assert.Contains("data-style-guide-open", script, StringComparison.Ordinal);
        Assert.Contains("data-header-hidden", script, StringComparison.Ordinal);
    }

    private static string FindFile(string relativePath)
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null)
        {
            var candidate = Path.Combine(directory.FullName, "site", "src", "VirtualEconomyIndex.Web", relativePath);
            if (File.Exists(candidate))
            {
                return candidate;
            }

            directory = directory.Parent;
        }

        throw new FileNotFoundException(relativePath);
    }
}
